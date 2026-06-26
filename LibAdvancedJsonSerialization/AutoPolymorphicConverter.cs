using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class AutoPolymorphicConverter<T> : JsonConverter<T>
        where T : class
    {
        public bool IsForInterface { get; set; }
        public List<Assembly> TypeLookupAssemblies { get; } = new();

        public override bool CanConvert(Type typeToConvert)
            => typeToConvert == typeof(T);

        private static Type FindMaxInterface(Type type)
        {
            var maxInterface = typeof(T);
            var typeInterfaces = type.GetInterfaces();

            bool continueIterate = true;
            while (continueIterate)
            {
                continueIterate = false;
                foreach (var typeInterface in typeInterfaces)
                {
                    if (typeInterface != maxInterface &&
                        maxInterface.IsAssignableFrom(typeInterface))
                    {
                        maxInterface = typeInterface;
                        continueIterate = true;
                    }
                }
            }

            return maxInterface;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            var finalType = IsForInterface ?
                FindMaxInterface(value.GetType()) :
                value.GetType();

            var node = JsonSerializer.SerializeToNode(value, finalType, options);

            if (node is JsonObject jObj)
            {
                jObj["$type"] = finalType.FullName;
                jObj.WriteTo(writer, options);
            }
            else
            {
                writer.WriteNullValue();
            }
        }

        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            var node = JsonNode.Parse(ref reader);

            if (node is not JsonObject payload)
            {
                throw new JsonException($"Expected JSON object for interface type '{typeToConvert}'.");
            }

            if (SingletonReferenceHandler.TryResolveReference(payload, options, out var referenceValue))
            {
                return (T)referenceValue;
            }

            if (payload.TryGetPropertyValue("$type", out var typeJson) &&
                typeJson is not null &&
                typeJson.GetValueKind() == JsonValueKind.String)
            {
                typeToConvert = TypeLookupAssemblies
                    .Select(asm => asm.GetType(typeJson.GetValue<string>()))
                    .Where(t => t is not null)
                    .First()!;

                payload.Remove("$type");
            }

            var value = JsonSerializer.Deserialize(payload, typeToConvert, options)!;

            return (T?)value;
        }
    }
}
