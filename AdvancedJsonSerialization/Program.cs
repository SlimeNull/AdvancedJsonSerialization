// See https://aka.ms/new-console-template for more information
using AdvancedJsonSerialization;
using LibAdvancedJsonSerialization;
using System.Text.Json;

Console.WriteLine("Hello, World!");

A complexObject = new C()
{
    MemberA = "ValueA",
    SomePropertyOnlyInClass = "QWQ",
    SomeCollection =
    {
        1, 2, 3, 4, 5
    },
    CCCValue = new CustomContructorClass("A", "B"),
    Vector = new Int2(10, 20)
};

B complexObject2 = new B()
{
    MemberA = "ValueA",
    MemberB = "ValueB",
    SomePropertyOnlyInClass = "AWA",
    SomeCollection =
    {
        7, 8, 9, 10
    }
};

complexObject.Other = complexObject2;
complexObject2.Other = complexObject;

var singletonReferenceHandler = new SingletonReferenceHandler();

var serializeOptions = new JsonSerializerOptions()
{
    WriteIndented = true,
    ReferenceHandler = singletonReferenceHandler,
    Converters =
    {
        new CommonParseConverter(),
        new AutoPolymorphicConverter<A>(),
        new AutoPolymorphicConverter<IA>() { IsForInterface = true, },
    }
};

var deserializedOptions = new JsonSerializerOptions()
{
    ReferenceHandler = singletonReferenceHandler,
    Converters =
    {
        new AutoPopulateMemberCollectionConverter<A>(),
        new CommonParseConverter(),
        new AutoPolymorphicConverter<A>()
        {
            TypeLookupAssemblies = { typeof(A).Assembly }
        },
        new AutoPolymorphicConverter<IA>()
        {
            IsForInterface = true,
            TypeLookupAssemblies = { typeof(A).Assembly }
        },
        new InterfaceProxyConverter()
        {
            TypesToProxy = { typeof(IA) },
            TypeLookupAssemblies = { typeof(A).Assembly }
        },
        new CustomConstructorConverter(),
    }
};

var json = JsonSerializer.Serialize(complexObject, serializeOptions);
Console.WriteLine("序列化出来的:");
Console.WriteLine(json);

singletonReferenceHandler.Reset();
var deserializedObject = JsonSerializer.Deserialize<A>(json, deserializedOptions);

singletonReferenceHandler.Reset();
Console.WriteLine("反序列化出来然后在序列化的:");
var json2 = JsonSerializer.Serialize(deserializedObject, serializeOptions);
Console.WriteLine(json2);

