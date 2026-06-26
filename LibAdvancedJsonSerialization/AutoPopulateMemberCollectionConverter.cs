using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class AutoPopulateMemberCollectionConverter<T> : JsonConverter<T>
    {
        private static void PopulateChildrenIntoCollection(
            object? targetObject,
            JsonArray children,
            JsonSerializerOptions options)
        {
            if (targetObject is null)
                throw new InvalidOperationException("The collection value to populate is null.");

            var targetType = targetObject.GetType();

            // Array / T[]
            if (targetObject is Array array)
            {
                var itemType = targetType.GetElementType()
                    ?? throw new InvalidOperationException("Can not determine array element type.");

                if (array.Length < children.Count)
                    throw new InvalidOperationException("Array length is insufficient to populate all child elements.");

                for (var i = 0; i < children.Count; i++)
                {
                    var value = JsonSerializer.Deserialize(children[i], itemType, options);
                    array.SetValue(value, i);
                }

                return;
            }

            // IList<T>
            var collectionInterface = targetType
                .GetInterfaces()
                .Concat(new[] { targetType })
                .FirstOrDefault(t =>
                    t.IsGenericType &&
                    t.GetGenericTypeDefinition() == typeof(ICollection<>));

            if (collectionInterface is not null)
            {
                var itemType = collectionInterface.GetGenericArguments()[0];

                var isReadOnlyProperty = collectionInterface.GetProperty("IsReadOnly");
                if (isReadOnlyProperty?.GetValue(targetObject) is true)
                    throw new InvalidOperationException("The collection to populate is not writable.");

                var addMethod = collectionInterface.GetMethod("Add")
                    ?? throw new InvalidOperationException("The collection to populate is not writable.");

                foreach (var item in children)
                {
                    var value = JsonSerializer.Deserialize(item, itemType, options);
                    addMethod.Invoke(targetObject, new[] { value });
                }

                return;
            }

            // non-generic IList
            if (targetObject is IList list)
            {
                if (list.IsReadOnly || list.IsFixedSize)
                    throw new InvalidOperationException("The collection to populate is not writable.");

                foreach (var item in children)
                {
                    var value = JsonSerializer.Deserialize<object>(item, options);
                    list.Add(value);
                }

                return;
            }

            throw new InvalidOperationException("The object to populate is not a writable collection.");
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
                return (T?)referenceValue;
            }

            var subOptions = new JsonSerializerOptions(options);
            subOptions.Converters.Remove(this);

            var value = (T?)JsonSerializer.Deserialize(payload, typeToConvert, subOptions);

            if (value is { })
            {
                var actualType = value.GetType();
                foreach (var property in actualType.GetProperties())
                {
                    if (property.CanWrite ||
                        !payload.TryGetPropertyValue(property.Name, out var propertyValueNode) ||
                        propertyValueNode is null)
                    {
                        continue;
                    }

                    if (propertyValueNode.GetValueKind() == JsonValueKind.Array ||
                        (propertyValueNode.GetValueKind() == JsonValueKind.Object &&
                        propertyValueNode.AsObject().TryGetPropertyValue("$values", out propertyValueNode) &&
                        propertyValueNode is JsonArray))
                    {
                        var collection = property.GetValue(value);
                        PopulateChildrenIntoCollection(collection, (JsonArray)propertyValueNode, options);
                    }
                }
            }

            return value;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            options.Converters.Remove(this);
            JsonSerializer.Serialize(writer, value, options);
            options.Converters.Add(this);
        }
    }
}
