using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Beskar.Jobs.Common.Serialization;

/// <summary>
/// Default <see cref="System.Text.Json"/> implementation of <see cref="IJobPayloadSerializer"/>.
/// Uses source-generated <see cref="JobsJsonSerializerContext"/> metadata for all built-in control payloads and
/// supports user-supplied <see cref="IJsonTypeInfoResolver"/> / <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>
/// instances for full NativeAOT and trimming compatibility.
/// </summary>
public sealed class JsonJobPayloadSerializer : IJobPayloadSerializer
{
   private static readonly JsonSerializerOptions DefaultOptions = CreateDefaultOptions();

   private readonly JsonSerializerOptions _sourceGenOptions;
   private readonly JsonSerializerOptions? _reflectionOptions;
   private readonly bool _allowReflectionFallback;

   /// <summary>
   /// Gets the default serializer instance using source-generated metadata for built-in types
   /// and falling back to reflection when <see cref="JsonSerializer.IsReflectionEnabledByDefault"/> is enabled.
   /// </summary>
   public static JsonJobPayloadSerializer Default { get; } = new();

   /// <summary>
   /// Gets a strictly NativeAOT-safe serializer instance backed solely by <see cref="JobsJsonSerializerContext.Default"/>.
   /// </summary>
   public static JsonJobPayloadSerializer DefaultAot { get; } = CreateAot();

   /// <summary>Gets the configured <see cref="JsonSerializerOptions"/>.</summary>
   public JsonSerializerOptions Options { get; }

   /// <summary>
   /// Initializes a new <see cref="JsonJobPayloadSerializer"/> using source-generated metadata for built-in control types
   /// and optional reflection fallback in non-AOT environments.
   /// </summary>
   public JsonJobPayloadSerializer(JsonSerializerOptions? options = null)
   {
      Options = options ?? DefaultOptions;
      _reflectionOptions = Options;
      _allowReflectionFallback = true;
      _sourceGenOptions = BuildSourceGenOptions(options, additionalResolvers: []);
   }

   /// <summary>
   /// Initializes a strictly NativeAOT-safe <see cref="JsonJobPayloadSerializer"/> combining
   /// <paramref name="typeInfoResolver"/> with <see cref="JobsJsonSerializerContext.Default"/>.
   /// </summary>
   public JsonJobPayloadSerializer(
      IJsonTypeInfoResolver typeInfoResolver,
      JsonSerializerOptions? baseOptions = null)
   {
      ArgumentNullException.ThrowIfNull(typeInfoResolver);

      _sourceGenOptions = BuildSourceGenOptions(baseOptions, [typeInfoResolver]);
      Options = _sourceGenOptions;
      _allowReflectionFallback = false;
   }

   private JsonJobPayloadSerializer(JsonSerializerOptions sourceGenOptions, bool allowReflectionFallback)
   {
      _sourceGenOptions = sourceGenOptions;
      Options = sourceGenOptions;
      _allowReflectionFallback = allowReflectionFallback;
   }

   /// <summary>
   /// Creates a strictly NativeAOT-safe serializer combining <see cref="JobsJsonSerializerContext.Default"/>
   /// with any user-supplied <see cref="IJsonTypeInfoResolver"/> or <see cref="System.Text.Json.Serialization.JsonSerializerContext"/> instances.
   /// </summary>
   public static JsonJobPayloadSerializer CreateAot(params IJsonTypeInfoResolver[] typeInfoResolvers)
   {
      ArgumentNullException.ThrowIfNull(typeInfoResolvers);

      var sourceGenOptions = BuildSourceGenOptions(baseOptions: null, typeInfoResolvers);
      return new JsonJobPayloadSerializer(sourceGenOptions, allowReflectionFallback: false);
   }

   /// <summary>
   /// Creates a strictly NativeAOT-safe serializer combining <see cref="JobsJsonSerializerContext.Default"/>
   /// with <paramref name="baseOptions"/> and any user-supplied <see cref="IJsonTypeInfoResolver"/> instances.
   /// </summary>
   public static JsonJobPayloadSerializer CreateAot(
      JsonSerializerOptions baseOptions,
      params IJsonTypeInfoResolver[] typeInfoResolvers)
   {
      ArgumentNullException.ThrowIfNull(baseOptions);
      ArgumentNullException.ThrowIfNull(typeInfoResolvers);

      var sourceGenOptions = BuildSourceGenOptions(baseOptions, typeInfoResolvers);
      return new JsonJobPayloadSerializer(sourceGenOptions, allowReflectionFallback: false);
   }

   /// <inheritdoc />
   public byte[] Serialize<T>(T value)
   {
      if (value is null)
      {
         return [];
      }

      if (value is byte[] rawBytes)
      {
         return rawBytes;
      }

      if (_sourceGenOptions.TryGetTypeInfo(typeof(T), out var typeInfo))
      {
         return JsonSerializer.SerializeToUtf8Bytes(value, (JsonTypeInfo<T>)typeInfo);
      }

      if (_allowReflectionFallback && RuntimeFeature.IsDynamicCodeSupported && JsonSerializer.IsReflectionEnabledByDefault)
      {
         return SerializeWithReflection(value, _reflectionOptions ?? Options);
      }

      throw CreateMissingTypeInfoException(typeof(T));
   }

   /// <inheritdoc />
   public T? Deserialize<T>(ReadOnlySpan<byte> payload)
   {
      if (payload.IsEmpty)
      {
         return default;
      }

      if (typeof(T) == typeof(byte[]))
      {
         return (T)(object)payload.ToArray();
      }

      if (_sourceGenOptions.TryGetTypeInfo(typeof(T), out var typeInfo))
      {
         return JsonSerializer.Deserialize(payload, (JsonTypeInfo<T>)typeInfo);
      }

      if (_allowReflectionFallback && RuntimeFeature.IsDynamicCodeSupported && JsonSerializer.IsReflectionEnabledByDefault)
      {
         return DeserializeWithReflection<T>(payload, _reflectionOptions ?? Options);
      }

      throw CreateMissingTypeInfoException(typeof(T));
   }

   [UnconditionalSuppressMessage("Trimming", "IL2026",
      Justification = "Built-in Beskar.Jobs models use JobsJsonSerializerContext. Reflection fallback is gated by RuntimeFeature.IsDynamicCodeSupported and JsonSerializer.IsReflectionEnabledByDefault, and disabled in CreateAot/UseJsonContext and NativeAOT.")]
   [UnconditionalSuppressMessage("AOT", "IL3050",
      Justification = "Built-in Beskar.Jobs models use JobsJsonSerializerContext. Reflection fallback is gated by RuntimeFeature.IsDynamicCodeSupported and JsonSerializer.IsReflectionEnabledByDefault, and disabled in CreateAot/UseJsonContext and NativeAOT.")]
   private static byte[] SerializeWithReflection<T>(T value, JsonSerializerOptions options)
   {
      return JsonSerializer.SerializeToUtf8Bytes(value, options);
   }

   [UnconditionalSuppressMessage("Trimming", "IL2026",
      Justification = "Built-in Beskar.Jobs models use JobsJsonSerializerContext. Reflection fallback is gated by RuntimeFeature.IsDynamicCodeSupported and JsonSerializer.IsReflectionEnabledByDefault, and disabled in CreateAot/UseJsonContext and NativeAOT.")]
   [UnconditionalSuppressMessage("AOT", "IL3050",
      Justification = "Built-in Beskar.Jobs models use JobsJsonSerializerContext. Reflection fallback is gated by RuntimeFeature.IsDynamicCodeSupported and JsonSerializer.IsReflectionEnabledByDefault, and disabled in CreateAot/UseJsonContext and NativeAOT.")]
   private static T? DeserializeWithReflection<T>(ReadOnlySpan<byte> payload, JsonSerializerOptions options)
   {
      return JsonSerializer.Deserialize<T>(payload, options);
   }

   private static JsonSerializerOptions CreateDefaultOptions() => new()
   {
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
      PropertyNameCaseInsensitive = true
   };

   private static JsonSerializerOptions BuildSourceGenOptions(
      JsonSerializerOptions? baseOptions,
      IJsonTypeInfoResolver[] additionalResolvers)
   {
      var options = baseOptions is not null
         ? new JsonSerializerOptions(baseOptions)
         : CreateDefaultOptions();

      var resolverList = new List<IJsonTypeInfoResolver>(additionalResolvers.Length + 2);

      for (var i = 0; i < additionalResolvers.Length; i++)
      {
         var resolver = additionalResolvers[i];
         if (resolver is not null)
         {
            resolverList.Add(resolver);
         }
      }

      if (baseOptions?.TypeInfoResolver is not null)
      {
         resolverList.Add(baseOptions.TypeInfoResolver);
      }

      resolverList.Add(JobsJsonSerializerContext.Default);

      options.TypeInfoResolver = resolverList.Count == 1
         ? resolverList[0]
         : JsonTypeInfoResolver.Combine([.. resolverList]);

      options.MakeReadOnly();
      return options;
   }

   private static NotSupportedException CreateMissingTypeInfoException(Type type)
   {
      return new NotSupportedException(
         $"JSON metadata for type '{type.FullName}' is not registered in the configured JsonSerializerContext / IJsonTypeInfoResolver. " +
         "Register the type in a [JsonSerializable] JsonSerializerContext and pass it via UseJsonContext(...) or JsonJobPayloadSerializer.CreateAot(...).");
   }
}
