using System.Collections;
using System.Reflection;
using Beskar.Memory.Flags;
using Beskar.Networking.Protocol.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Beskar.Networking.Protocol.Tests;

public sealed class FramingProtocolGeneratorCacheabilityAndStrictModeTests
{
   private static readonly Lazy<Type> GeneratorType = new(() =>
   {
      var generatorPath = Path.Combine(AppContext.BaseDirectory, "Beskar.Networking.Protocol.Generators.dll");
      var assembly = global::System.Reflection.Assembly.LoadFrom(generatorPath);
      return assembly.GetType("Beskar.Networking.Protocol.Generators.FramingProtocolGenerator", throwOnError: true)
         ?? throw new InvalidOperationException("FramingProtocolGenerator type not found.");
   });

   private static ISourceGenerator CreateGenerator()
   {
      var instance = Activator.CreateInstance(GeneratorType.Value);
      return instance switch
      {
         IIncrementalGenerator ig => ig.AsSourceGenerator(),
         ISourceGenerator sg => sg,
         _ => throw new InvalidOperationException("Loaded type does not implement a Roslyn generator interface.")
      };
   }

   private static MetadataReference[] GetMetadataReferences()
   {
      return AppDomain.CurrentDomain.GetAssemblies()
         .Where(static a => !a.IsDynamic
            && !string.IsNullOrEmpty(a.Location)
            && !string.Equals(a.GetName().Name, "Beskar.Networking.Protocol.Generators", StringComparison.OrdinalIgnoreCase))
         .Select(static a => a.Location)
         .Append(typeof(GenerateFramingProtocolAttribute).Assembly.Location)
         .Append(typeof(PackedBools8).Assembly.Location)
         .Distinct(StringComparer.OrdinalIgnoreCase)
         .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
         .ToArray();
   }

   private static CSharpCompilation CreateCompilation(
      SyntaxTree[] trees,
      NullableContextOptions nullableContext = NullableContextOptions.Enable,
      bool strictWarnings = false)
   {
      var specificDiagnostics = strictWarnings
         ? new Dictionary<string, ReportDiagnostic>
         {
            ["CS1591"] = ReportDiagnostic.Error,
            ["CS0618"] = ReportDiagnostic.Error,
            ["CS0612"] = ReportDiagnostic.Error
         }
         : null;

      var options = new CSharpCompilationOptions(
         OutputKind.DynamicallyLinkedLibrary,
         nullableContextOptions: nullableContext,
         generalDiagnosticOption: strictWarnings ? ReportDiagnostic.Error : ReportDiagnostic.Default,
         specificDiagnosticOptions: specificDiagnostics);

      return CSharpCompilation.Create(
         "FramingProtocolIncrementalTestAssembly",
         trees,
         GetMetadataReferences(),
         options);
   }

   private static GeneratorDriver CreateTrackingDriver()
   {
      return CSharpGeneratorDriver.Create(
         [CreateGenerator()],
         driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
   }

   [Test]
   public async Task UnrelatedFileEditHitsCachedIncrementalSteps()
   {
      const string protocolSource = """
         using System.Buffers;
         using Beskar.Memory.Flags;
         using Beskar.Networking.Protocol.Attributes;

         namespace TestProtocol;

         [GenerateFramingProtocol]
         public partial struct SampleFrame
         {
            [MagicBytes(0x42, 0x4B, Order = 0)]
            public partial bool Magic { get; }

            [VersionField(Order = 1)]
            public byte Version { get; set; }

            [FlagsField(Order = 2)]
            public PackedBools8 Flags { get; set; }

            [VarNumberField(Order = 3)]
            public int PayloadLength { get; set; }

            [ByteSequenceField(nameof(PayloadLength), Order = 4)]
            public ReadOnlySequence<byte> Payload { get; set; }
         }
         """;

      const string unrelatedV1 = """
         namespace TestProtocol;

         public sealed class UnrelatedHelper
         {
            public int Version => 1;
         }
         """;

      const string unrelatedV2 = """
         namespace TestProtocol;

         public sealed class UnrelatedHelper
         {
            public int Version => 2;
            public string Name => "updated";
         }
         """;

      var protocolTree = CSharpSyntaxTree.ParseText(protocolSource, path: "SampleFrame.cs");
      var unrelatedTreeV1 = CSharpSyntaxTree.ParseText(unrelatedV1, path: "Unrelated.cs");
      var compilation1 = CreateCompilation([protocolTree, unrelatedTreeV1]);

      var driver = CreateTrackingDriver();
      driver = driver.RunGenerators(compilation1);

      var run1 = driver.GetRunResult().Results[0];
      await Assert.That(run1.GeneratedSources.Length).IsEqualTo(1);

      var unrelatedTreeV2 = CSharpSyntaxTree.ParseText(unrelatedV2, path: "Unrelated.cs");
      var compilation2 = compilation1.ReplaceSyntaxTree(unrelatedTreeV1, unrelatedTreeV2);

      driver = driver.RunGenerators(compilation2);
      var run2 = driver.GetRunResult().Results[0];

      await Assert.That(run2.TrackedSteps.ContainsKey("FramingProtocolTransform")).IsTrue();
      var transformReasons = run2.TrackedSteps["FramingProtocolTransform"]
         .SelectMany(static s => s.Outputs)
         .Select(static o => o.Reason)
         .ToArray();
      await Assert.That(transformReasons.Length).IsEqualTo(1);
      await Assert.That(transformReasons.All(static r => r is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue();

      var outputReasons = run2.TrackedOutputSteps
         .SelectMany(static kvp => kvp.Value)
         .SelectMany(static s => s.Outputs)
         .Select(static o => o.Reason)
         .ToArray();
      await Assert.That(outputReasons.Length).IsGreaterThan(0);
      await Assert.That(outputReasons.All(static r => r is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue();
   }

   [Test]
   public async Task UnrelatedNonMatchingDeclarationsDoNotInvalidateCachedOutputs()
   {
      const string protocolSource = """
         using Beskar.Networking.Protocol.Attributes;

         namespace TestProtocol;

         [GenerateFramingProtocol]
         public partial struct MinimalFrame
         {
            [VersionField(Order = 0)]
            public byte Version { get; set; }
         }
         """;

      const string noiseSource = """
         using System;

         namespace TestProtocol;

         [Obsolete("not a frame")]
         public struct UnrelatedStruct
         {
            public int Code { get; set; }
         }
         """;

      var protocolTree = CSharpSyntaxTree.ParseText(protocolSource, path: "MinimalFrame.cs");
      var compilation1 = CreateCompilation([protocolTree]);

      var driver = CreateTrackingDriver();
      driver = driver.RunGenerators(compilation1);

      var compilation2 = compilation1.AddSyntaxTrees(CSharpSyntaxTree.ParseText(noiseSource, path: "Noise.cs"));
      driver = driver.RunGenerators(compilation2);

      var run2 = driver.GetRunResult().Results[0];
      await Assert.That(run2.GeneratedSources.Length).IsEqualTo(1);

      var outputReasons = run2.TrackedOutputSteps
         .SelectMany(static kvp => kvp.Value)
         .SelectMany(static s => s.Outputs)
         .Select(static o => o.Reason)
         .ToArray();
      await Assert.That(outputReasons.Length).IsGreaterThan(0);
      await Assert.That(outputReasons.All(static r => r is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged)).IsTrue();
   }

   [Test]
   public async Task PipelineOutputsContainNoForbiddenRoslynTypesOrReferenceCollections()
   {
      const string protocolSource = """
         using System.Buffers;
         using Beskar.Memory.Flags;
         using Beskar.Networking.Protocol.Attributes;

         namespace TestProtocol;

         [GenerateFramingProtocol]
         public partial struct AuditedFrame
         {
            [MagicBytes(0xAA, 0xBB, Order = 0)]
            public partial bool Magic { get; }

            [FlagsField(Order = 1)]
            public PackedBools16 Flags { get; set; }

            [VarNumberField(Order = 2)]
            public int Length { get; set; }

            [ByteSequenceField(nameof(Length), Order = 3)]
            public ReadOnlySequence<byte> Body { get; set; }
         }
         """;

      var compilation = CreateCompilation([CSharpSyntaxTree.ParseText(protocolSource, path: "AuditedFrame.cs")]);
      var driver = CreateTrackingDriver();
      driver = driver.RunGenerators(compilation);

      var runResult = driver.GetRunResult().Results[0];
      await Assert.That(runResult.TrackedSteps.ContainsKey("FramingProtocolTransform")).IsTrue();

      var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
      foreach (var step in runResult.TrackedSteps["FramingProtocolTransform"])
      {
         foreach (var (value, _) in step.Outputs)
         {
            AssertNoForbiddenTypes(value, visited);
         }
      }
   }

   [Test]
   [Arguments(NullableContextOptions.Disable)]
   [Arguments(NullableContextOptions.Enable)]
   public async Task StrictConsumerBuildWithXmlDocsAndObsoleteProducesZeroDiagnostics(
      NullableContextOptions nullableContext)
   {
      const string source = """
         using System;
         using System.Buffers;
         using Beskar.Memory.Flags;
         using Beskar.Networking.Protocol.Attributes;

         namespace StrictConsumer;

         /// <summary>Legacy protocol frame.</summary>
         [Obsolete("Use V2Frame instead.")]
         [GenerateFramingProtocol]
         public partial struct LegacyFrame
         {
            /// <summary>Gets the magic header check.</summary>
            [MagicBytes(0x42, 0x53, Order = 0)]
            public partial bool Magic { get; }

            /// <summary>Gets or sets the version.</summary>
            [VersionField(Order = 1)]
            public byte Version { get; set; }

            /// <summary>Gets or sets the flags.</summary>
            [FlagsField(Order = 2)]
            public PackedBools8 Flags { get; set; }

            /// <summary>Gets or sets the payload length.</summary>
            [VarNumberField(Order = 3)]
            public int PayloadLength { get; set; }

            /// <summary>Gets or sets the payload bytes.</summary>
            [ByteSequenceField(nameof(PayloadLength), Order = 4)]
            public ReadOnlySequence<byte> Payload { get; set; }
         }
         """;

      var parseOptions = CSharpParseOptions.Default.WithDocumentationMode(DocumentationMode.Diagnose);
      var tree = CSharpSyntaxTree.ParseText(source, parseOptions, path: "LegacyFrame.cs");
      var compilation = CreateCompilation([tree], nullableContext, strictWarnings: true);

      var driver = CSharpGeneratorDriver.Create([CreateGenerator()], parseOptions: parseOptions);
      driver = (CSharpGeneratorDriver)driver.RunGeneratorsAndUpdateCompilation(
         compilation,
         out var outputCompilation,
         out var generatorDiagnostics);

      await Assert.That(generatorDiagnostics.IsEmpty).IsTrue();

      var generatedSources = driver.GetRunResult().Results[0].GeneratedSources;
      await Assert.That(generatedSources.Length).IsEqualTo(1);

      var text = generatedSources[0].SourceText.ToString();
      await Assert.That(text.Contains("#nullable enable", StringComparison.Ordinal)).IsTrue();
      await Assert.That(text.Contains("CS1591", StringComparison.Ordinal)).IsTrue();
      await Assert.That(text.Contains("CS0618", StringComparison.Ordinal)).IsTrue();
      await Assert.That(text.Contains("CS0612", StringComparison.Ordinal)).IsTrue();

      using var peStream = new MemoryStream();
      using var xmlStream = new MemoryStream();
      var emitResult = outputCompilation.Emit(peStream, xmlDocumentationStream: xmlStream);

      var problems = emitResult.Diagnostics
         .Where(static d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
         .ToArray();

      await Assert.That(emitResult.Success).IsTrue();
      await Assert.That(problems.Length).IsEqualTo(0);
   }

   private static void AssertNoForbiddenTypes(object? value, HashSet<object> visited)
   {
      if (value is null) return;

      var type = value.GetType();
      if (type.IsPrimitive || type == typeof(string) || type.IsEnum || type == typeof(decimal))
      {
         return;
      }

      if (!type.IsValueType && !visited.Add(value))
      {
         return;
      }

      if (value is ISymbol or SyntaxNode or SemanticModel or Location or Compilation)
      {
         throw new InvalidOperationException($"Forbidden Roslyn type '{type.FullName}' found in incremental pipeline output.");
      }

      if (type.IsArray)
      {
         throw new InvalidOperationException($"Forbidden raw array type '{type.FullName}' found in incremental pipeline output.");
      }

      if (type.IsGenericType)
      {
         var genericDef = type.GetGenericTypeDefinition();
         if (genericDef == typeof(List<>) || genericDef == typeof(Dictionary<,>) || genericDef == typeof(HashSet<>))
         {
            throw new InvalidOperationException($"Forbidden reference-compared collection '{type.FullName}' found in incremental pipeline output.");
         }

         if (type.Name == "SequenceArray`1")
         {
            foreach (var element in (IEnumerable)value)
            {
               AssertNoForbiddenTypes(element, visited);
            }

            return;
         }
      }

      foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
      {
         AssertNoForbiddenTypes(field.GetValue(value), visited);
      }
   }
}
