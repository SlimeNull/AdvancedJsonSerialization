using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class SingletonReferenceHandler : ReferenceHandler
    {
        public SingletonReferenceHandler() => Reset();
        private ReferenceResolver? _rootedResolver;
        public override ReferenceResolver CreateResolver() => _rootedResolver!;
        public void Reset() => _rootedResolver = new PreserveReferenceResolver();

        public static void AddReferenceIsNecessary(JsonObject jsonObject, object value, JsonSerializerOptions options)
        {
            if (jsonObject.TryGetPropertyValue("$id", out var propertyValueNode) &&
                propertyValueNode is not null &&
                propertyValueNode.GetValueKind() == JsonValueKind.String)
            {
                if (options?.ReferenceHandler is SingletonReferenceHandler referenceHandler)
                {
                    referenceHandler.CreateResolver().AddReference(propertyValueNode.GetValue<string>(), value);
                }
                else
                {
                    throw new InvalidOperationException("Can not add reference");
                }
            }
        }

        public static bool TryResolveReference(JsonObject jsonObject, JsonSerializerOptions options, [NotNullWhen(true)] out object? value)
        {
            if (jsonObject.TryGetPropertyValue("$ref", out var propertyValueNode) &&
                propertyValueNode is not null &&
                propertyValueNode.GetValueKind() == JsonValueKind.String)
            {
                if (options?.ReferenceHandler is SingletonReferenceHandler referenceHandler)
                {
                    value = referenceHandler.CreateResolver().ResolveReference(propertyValueNode.GetValue<string>());
                    return true;
                }
                else
                {
                    throw new InvalidOperationException("Can not resolve reference");
                }
            }

            value = null;
            return false;
        }
    }
}
