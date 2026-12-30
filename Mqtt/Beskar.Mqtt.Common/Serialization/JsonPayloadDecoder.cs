using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Beskar.Mqtt.Common.Serialization;

/// <summary>
/// A JSON-based payload decoder utilizing <see cref="System.Text.Json.JsonSerializer"/>.
/// Supports custom <see cref="JsonSerializerOptions"/> or source-generated <see cref="JsonTypeInfo{T}"/>.
/// </summary>
/// <typeparam name="T">The decoded target type.</typeparam>
public sealed class JsonPayloadDecoder<T> : IMqttPayloadDecoder<T>
{
   private const string ReflectionSerializationMessage =
      "Reflection-based JSON deserialization is not trim or NativeAOT compatible. Use the JsonTypeInfo<T> overload instead.";

   private readonly JsonSerializerOptions? _options;
   private readonly JsonTypeInfo<T>? _typeInfo;

   [RequiresUnreferencedCode(ReflectionSerializationMessage)]
   [RequiresDynamicCode(ReflectionSerializationMessage)]
   public JsonPayloadDecoder(JsonSerializerOptions? options = null)
   {
      _options = options;
   }

   public JsonPayloadDecoder(JsonTypeInfo<T> typeInfo)
   {
      _typeInfo = typeInfo ?? throw new ArgumentNullException(nameof(typeInfo));
   }

   public T Decode(ReadOnlyMemory<byte> payload)
   {
      if (_typeInfo is not null)
      {
         return JsonSerializer.Deserialize(payload.Span, _typeInfo)!;
      }

      return DeserializeWithReflection(payload.Span, _options);
   }

   [UnconditionalSuppressMessage("Trimming", "IL2026",
      Justification = "Reflection path is only reachable via the RequiresUnreferencedCode constructor.")]
   [UnconditionalSuppressMessage("AOT", "IL3050",
      Justification = "Reflection path is only reachable via the RequiresDynamicCode constructor.")]
   private static T DeserializeWithReflection(ReadOnlySpan<byte> payload, JsonSerializerOptions? options)
   {
      return JsonSerializer.Deserialize<T>(payload, options)!;
   }
}
