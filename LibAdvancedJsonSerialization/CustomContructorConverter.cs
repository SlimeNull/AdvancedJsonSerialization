using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class CustomConstructorConverter : JsonConverter<object>
    {
        private static ConstructorInfo? FindConstructor(Type type)
        {
            var constructors = type.GetConstructors();

            foreach (var constructor in constructors)
            {
                if (constructor.IsPublic &&
                    constructor.GetParameters().Length == 0)
                {
                    return null;
                }
            }

            foreach (var constructor in constructors)
            {
                if (constructor.GetCustomAttribute<JsonConstructorAttribute>() is not null)
                {
                    return constructor;
                }
            }

            return null;
        }

        private static ParameterInfo? FindParameter(ParameterInfo[] parameters, string parameterName)
        {
            foreach (var parameter in parameters)
            {
                if (string.Equals(parameter.Name, parameterName, StringComparison.OrdinalIgnoreCase))
                {
                    return parameter;
                }
            }

            return null;
        }

        public override bool CanConvert(Type typeToConvert)
            => FindConstructor(typeToConvert) != null;

        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new InvalidOperationException();
            }

            var jObj = JsonNode.Parse(ref reader) as JsonObject;
            if (jObj is null)
                return null;

            if (SingletonReferenceHandler.TryResolveReference(jObj, options, out var referenceValue))
            {
                return referenceValue;
            }

            var constructor = FindConstructor(typeToConvert)!;
            var constructorParameters = constructor.GetParameters();
            var parameterValues = new object?[constructorParameters.Length];
            foreach (var kv in jObj)
            {
                if (FindParameter(constructorParameters, kv.Key) is not { } parameter)
                {
                    continue;
                }

                parameterValues[parameter.Position] = JsonSerializer.Deserialize(kv.Value, parameter.ParameterType, options);
            }

            var value = constructor.Invoke(parameterValues);
            SingletonReferenceHandler.AddReferenceIsNecessary(jObj, value, options);

            return value;
        }

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}
