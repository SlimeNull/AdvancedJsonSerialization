using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class CommonParseConverter : JsonConverter<object>
    {
        private static readonly Type[] _requiredParseMethodParameters = new[] { typeof(string) };
        private readonly Dictionary<Type, MethodInfo?> _parseMethods = new Dictionary<Type, MethodInfo?>();

        private static MethodInfo? FindParseMethod(Type type)
            => type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null, _requiredParseMethodParameters, null);

        public override bool CanConvert(Type typeToConvert)
        {
            if (Nullable.GetUnderlyingType(typeToConvert) is { } nullableActualType)
            {
                typeToConvert = nullableActualType;
            }

            if (typeToConvert == typeof(bool) ||
                typeToConvert == typeof(decimal) ||
                typeToConvert == typeof(string) ||
                typeToConvert == typeof(DateTime) ||
                typeToConvert == typeof(DateTimeOffset) ||
                typeToConvert == typeof(Guid) ||
                typeToConvert == typeof(TimeSpan) ||
                typeToConvert == typeof(Uri) ||
                typeToConvert == typeof(Version) ||
                typeToConvert.IsEnum ||
                typeToConvert.IsPrimitive)
            {
                return false;
            }

            if (!_parseMethods.TryGetValue(typeToConvert, out var parseMethod))
            {
                _parseMethods[typeToConvert] = parseMethod = FindParseMethod(typeToConvert);
            }

            return parseMethod is not null;
        }

        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return default;
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException($"Expected string token, but got {reader.TokenType}.");
            }

            if (Nullable.GetUnderlyingType(typeToConvert) is { } nullableActualType)
            {
                typeToConvert = nullableActualType;
            }

            var text = reader.GetString()!;
            return _parseMethods[typeToConvert]!.Invoke(null, new object[] { text });
        }

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (value is IConvertible convertible)
            {
                writer.WriteStringValue(convertible.ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                writer.WriteStringValue(value.ToString());
            }
        }
    }
}
