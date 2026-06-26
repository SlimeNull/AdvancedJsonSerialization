using System;
using System.Collections.Generic;
using System.Text;

namespace AdvancedJsonSerialization
{
    public class A : IA
    {
        public string? MemberA { get; set; }
        public IA? Other { get; set; }
        public string? SomePropertyOnlyInClass { get; set; }
        public List<int> SomeCollection { get; } = new();
        public CustomContructorClass? CCCValue { get; set; }
        public Int2 Vector { get; set; }
    }

    public class B : A, IB
    {
        public string? MemberB { get; set; }
    }

    public class C : A, IC
    {
        public string? MemberC { get; set; }
    }

    public class CustomContructorClass
    {
        public CustomContructorClass(string a, string b)
        {
            A = a;
            B = b;
        }

        public string A { get; }
        public string B { get; }
    }

    public record struct Int2(int X, int Y)
    {
        public static Int2 Parse(string s)
        {
            var parts = s.Split(',');
            if (parts.Length != 2)
            {
                throw new FormatException("Invalid format for Int2. Expected format: 'X,Y'");
            }

            return new Int2(int.Parse(parts[0]), int.Parse(parts[1]));
        }

        public override string ToString()
            => $"{X},{Y}";
    }

    public interface IA { string? MemberA { get; set; } IA? Other { get; set; } }
    public interface IB : IA { string? MemberB { get; set; } }
    public interface IC : IA { string? MemberC { get; set; } }
}
