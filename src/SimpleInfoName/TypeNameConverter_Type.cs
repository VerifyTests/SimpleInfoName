// ReSharper disable MemberCanBePrivate.Global

// SimpleInfoName is fundamentally a reflection-based library for generating type names.
// Suppress AOT warnings as the library requires type metadata to be preserved by the caller.
#pragma warning disable IL2070 // 'this' argument does not satisfy 'DynamicallyAccessedMemberTypes'
#pragma warning disable IL2055 // Call to 'Type.MakeGenericType' can not be statically analyzed
#pragma warning disable IL3050 // Using member which has 'RequiresDynamicCodeAttribute'
#pragma warning disable IL2072 // Target parameter doesn't have matching annotations
#pragma warning disable IL2111 // Method with DynamicallyAccessedMembers is accessed via reflection

namespace SimpleInfoName;

public static partial class TypeNameConverter
{
    static Dictionary<Type, Func<Type, Type>> redirects = [];

    public static void AddRedirect<TFrom, TTo>() =>
        AddRedirect(typeof(TFrom), typeof(TTo));

    public static void AddRedirect(Type from, Type to) =>
        AddRedirect(from, _ => to);

    public static void AddRedirect(Type from, Func<Type, Type> convert) =>
        redirects[from] = convert;

    static ConcurrentDictionary<Type, string> cacheDictionary = [];

    public static string SimpleName(this Type type) =>
        cacheDictionary.GetOrAdd(type, Inner);

    // Computed on a miss, rather than seeding cacheDictionary. Every process pays for every seed,
    // and a seed costs more at startup than the single lookup it saves.
    static string? Alias(Type type) =>
        type switch
        {
            _ when type == typeof(object) => "object",
            _ when type == typeof(string) => "string",
            _ when type == typeof(bool) => "bool",
            _ when type == typeof(char) => "char",
            _ when type == typeof(sbyte) => "sbyte",
            _ when type == typeof(byte) => "byte",
            _ when type == typeof(short) => "short",
            _ when type == typeof(ushort) => "ushort",
            _ when type == typeof(int) => "int",
            _ when type == typeof(uint) => "uint",
            _ when type == typeof(long) => "long",
            _ when type == typeof(ulong) => "ulong",
            _ when type == typeof(nint) => "nint",
            _ when type == typeof(nuint) => "nuint",
            _ when type == typeof(decimal) => "decimal",
            _ when type == typeof(float) => "float",
            _ when type == typeof(double) => "double",
            // Not keywords. Listed so that their nullable forms get the `?` shorthand
            _ when type == typeof(Guid) => "Guid",
            _ when type == typeof(DateTime) => "DateTime",
            _ when type == typeof(DateTimeOffset) => "DateTimeOffset",
            _ when type == typeof(TimeSpan) => "TimeSpan",
#if NET5_0_OR_GREATER
            _ when type == typeof(Half) => "Half",
#endif
#if NET6_0_OR_GREATER
            _ when type == typeof(Date) => "DateOnly",
            _ when type == typeof(Time) => "TimeOnly",
#endif
#if NET7_0_OR_GREATER
            _ when type == typeof(Int128) => "Int128",
#endif
            _ => null
        };

    static string Inner(Type type)
    {
        if (Alias(type) is { } alias)
        {
            return alias;
        }

        // Other nullables, for example of an enum, keep the Nullable<T> form
        if (Nullable.GetUnderlyingType(type) is { } underlying &&
            Alias(underlying) is { } underlyingAlias)
        {
            return $"{underlyingAlias}?";
        }

        foreach (var redirect in redirects)
        {
            if (redirect.Key.IsAssignableFrom(type))
            {
                return redirect.Value(type).SimpleName();
            }
        }

        var name = type.Name;

        if (IsAnonType(name))
        {
            return "dynamic";
        }

        if (name[0] == '<' ||
            type.IsNested &&
            type.DeclaringType == typeof(Enumerable))
        {
            foreach (var iface in type.GetInterfaces())
            {
                if (!iface.IsGenericType ||
                    iface.GetGenericTypeDefinition() != typeof(IEnumerable<>))
                {
                    continue;
                }

                if (iface.GetGenericArguments()[0].IsAnonType())
                {
                    return "IEnumerable<dynamic>";
                }

                return SimpleName(iface);
            }
        }

        if (type.IsGenericParameter)
        {
            return name;
        }

        if (type.IsArray)
        {
            var elementType = type.GetElementType()!;
            var rank = type.GetArrayRank();

            return $"{SimpleName(elementType)}[{new string(',', rank - 1)}]";
        }

        Type? declaringType = null;
        if (type.IsGenericType)
        {
            var genericArguments = type.GetGenericArguments();
            if (type.IsNested)
            {
                declaringType = type.DeclaringType!;
                if (declaringType.IsGenericTypeDefinition)
                {
                    var parentGenericCount = declaringType.GetGenericArguments().Length;
                    var typeArguments = genericArguments.Take(parentGenericCount).ToArray();
                    declaringType = declaringType.MakeGenericType(typeArguments);
                    genericArguments = genericArguments.Skip(parentGenericCount).ToArray();
                }
            }

            if (genericArguments.Length != 0)
            {
                var tick = name.IndexOf('`');
                var builder = new StringBuilder();
                builder.Append(name, 0, tick);
                builder.Append('<');
                foreach (var argument in genericArguments)
                {
                    builder.Append(SimpleName(argument));
                    builder.Append(", ");
                }

                builder.Length -= 2;
                builder.Append('>');
                name = builder.ToString();
            }
        }
        else if (type.IsNested)
        {
            declaringType = type.DeclaringType!;
        }

        if (declaringType == null)
        {
            return name;
        }

        return $"{SimpleName(declaringType)}.{name}";
    }

    static bool IsAnonType(this Type type) =>
        type.Name.Contains("AnonymousType");

    static bool IsAnonType(string name) =>
        name.Contains("AnonymousType");
}