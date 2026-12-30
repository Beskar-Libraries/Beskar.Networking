using System.Text.Json.Serialization;

namespace Beskar.Jobs.Tests;

[JsonSourceGenerationOptions(
   PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(MultiplyJobArgs))]
[JsonSerializable(typeof(MultiplyJobResult))]
internal sealed partial class AotJobsTestJsonContext : JsonSerializerContext;
