using Castle.DynamicProxy;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace LibAdvancedJsonSerialization
{
    public class InterfaceProxyConverter : JsonConverter<object>
    {
        public List<Type> TypesToProxy { get; } = new List<Type>();
        public List<Assembly> TypeLookupAssemblies { get; } = new();

        public override bool CanConvert(Type typeToConvert)
        {
            if (!typeToConvert.IsInterface)
            {
                return false;
            }

            foreach (var typeToProxy in TypesToProxy)
            {
                if (typeToProxy.IsAssignableFrom(typeToConvert))
                {
                    return true;
                }
            }

            return false;
        }

        private class InterfaceInterceptor : IInterceptor
        {
            private readonly Type _targetInterface;
            private readonly JsonObject _payload;
            private readonly JsonSerializerOptions _deserializeOptions;

            private readonly Dictionary<string, object?> _propertyCache = new Dictionary<string, object?>();

            public InterfaceInterceptor(Type targetInterface, JsonObject payload, JsonSerializerOptions deserializeOptions)
            {
                _targetInterface = targetInterface;
                _payload = payload;
                _deserializeOptions = deserializeOptions;
            }

            private static bool IsPropertyGetInvocation(IInvocation invocation, out string propertyName)
            {
                propertyName = null!;

                var method = invocation.Method;

                if (!method.IsSpecialName ||
                    !method.Name.StartsWith("get_", StringComparison.Ordinal) ||
                    method.GetParameters().Length != 0 ||
                    method.ReturnType == typeof(void))
                {
                    return false;
                }

                propertyName = method.Name.Substring("get_".Length);
                return propertyName.Length > 0;
            }

            private object? VisitProperty(string propertyName, Type propertyType)
            {
                if (_propertyCache.TryGetValue(propertyName, out var cachedValue))
                {
                    return cachedValue;
                }

                if (!_payload.TryGetPropertyValue(propertyName, out var propertyValueNode))
                {
                    return null;
                }

                var createdValue = JsonSerializer.Deserialize(propertyValueNode, propertyType, _deserializeOptions);
                _propertyCache[propertyName] = createdValue;

                return createdValue;
            }

            public void WallAllProperties()
            {
                var interfaceProperties = _targetInterface.GetInterfaces()
                    .Append(_targetInterface)
                    .SelectMany(inter => inter.GetProperties())
                    .DistinctBy(prop => prop.Name)
                    .ToArray();

                foreach (var property in interfaceProperties)
                {
                    VisitProperty(property.Name, property.PropertyType);
                }
            }

            public void Intercept(IInvocation invocation)
            {
                if (!IsPropertyGetInvocation(invocation, out var propertyName))
                {
                    return;
                }

                invocation.ReturnValue = VisitProperty(propertyName, invocation.Method.ReturnType);
            }
        }

        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            var node = JsonNode.Parse(ref reader);

            if (node is not JsonObject payload)
            {
                throw new JsonException($"Expected JSON object for interface type '{typeToConvert}'.");
            }

            if (SingletonReferenceHandler.TryResolveReference(payload, options, out var referenceValue))
            {
                return referenceValue;
            }

            if (payload.TryGetPropertyValue("$type", out var typeJson) &&
                typeJson is not null &&
                typeJson.GetValueKind() == JsonValueKind.String)
            {
                typeToConvert = TypeLookupAssemblies
                    .Select(asm => asm.GetType(typeJson.GetValue<string>()))
                    .Where(t => t is not null)
                    .First()!;
            }

            var proxyGenerator = new ProxyGenerator();
            var interceptor = new InterfaceInterceptor(typeToConvert, payload, options);
            var proxy = proxyGenerator.CreateInterfaceProxyWithoutTarget(typeToConvert, interceptor);
            SingletonReferenceHandler.AddReferenceIsNecessary(payload, proxy, options);

            interceptor.WallAllProperties();

            return proxy;
        }

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            throw new NotSupportedException();
        }
    }
}
