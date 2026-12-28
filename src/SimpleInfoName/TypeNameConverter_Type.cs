// ReSharper disable MemberCanBePrivate.Global

// SimpleInfoName is fundamentally a reflection-based library for generating type names.
// Suppress AOT warnings as the library requires type metadata to be preserved by the caller.
#pragma warning disable IL2070 // 'this' argument does not satisfy 'DynamicallyAccessedMemberTypes'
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
            _ when type == typeof(void) => "void",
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

        if (FindRedirect(type) is { } redirect)
        {
            return redirect(type).SimpleName();
        }

        if (type.IsArray)
        {
            return ArrayName(type);
        }

        if (type.IsByRef)
        {
            return $"ref {SimpleName(type.GetElementType()!)}";
        }

        if (type.IsPointer)
        {
            return $"{SimpleName(type.GetElementType()!)}*";
        }

#if NET8_0_OR_GREATER
        if (type.IsFunctionPointer)
        {
            return FunctionPointerName(type);
        }
#endif

        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        var name = RemoveFileLocalPrefix(type.Name);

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
                if (IsEnumerable(iface))
                {
                    return SimpleName(iface);
                }
            }
        }

        return NameWithArguments(type, type.GetGenericArguments());
    }

    static Func<Type, Type>? FindRedirect(Type type)
    {
        foreach (var redirect in redirects)
        {
            if (redirect.Key.IsAssignableFrom(type))
            {
                return redirect.Value;
            }
        }

        return null;
    }

    // C# writes the outermost rank first, so int[][,] is an array of int[,]
    static string ArrayName(Type type)
    {
        var ranks = new StringBuilder();
        do
        {
            ranks.Append('[');
            ranks.Append(',', type.GetArrayRank() - 1);
            ranks.Append(']');
            type = type.GetElementType()!;
        } while (type.IsArray &&
                 FindRedirect(type) is null);

        return $"{SimpleName(type)}{ranks}";
    }

#if NET8_0_OR_GREATER
    static string FunctionPointerName(Type type)
    {
        var builder = new StringBuilder("delegate*");
        if (type.IsUnmanagedFunctionPointer)
        {
            builder.Append(" unmanaged");
        }

        builder.Append('<');
        foreach (var parameter in type.GetFunctionPointerParameterTypes())
        {
            builder.Append(SimpleName(parameter));
            builder.Append(", ");
        }

        builder.Append(SimpleName(type.GetFunctionPointerReturnType()));
        builder.Append('>');
        return builder.ToString();
    }
#endif

    // The declaring type of a closed generic is always the open definition, so the arguments are passed
    // down. Closing the definition with MakeGenericType instead would throw under AOT.
    static string NameWithArguments(Type type, Type[] arguments)
    {
        var name = RemoveFileLocalPrefix(type.Name);
        var declaringType = type.DeclaringType;

        // The arguments of a nested type start with those of its declaring type
        var inheritedCount = declaringType?.GetGenericArguments().Length ?? 0;
        var count = type.GetGenericArguments().Length;
        if (count > inheritedCount)
        {
            var builder = new StringBuilder();
            builder.Append(name, 0, name.IndexOf('`'));
            builder.Append('<');
            for (var i = inheritedCount; i < count; i++)
            {
                builder.Append(SimpleName(arguments[i]));
                builder.Append(", ");
            }

            builder.Length -= 2;
            builder.Append('>');
            name = builder.ToString();
        }

        if (declaringType == null)
        {
            return name;
        }

        if (inheritedCount == 0)
        {
            return $"{SimpleName(declaringType)}.{name}";
        }

        if (FindRedirect(declaringType) is { } redirect)
        {
            return $"{redirect(declaringType).SimpleName()}.{name}";
        }

        return $"{NameWithArguments(declaringType, arguments)}.{name}";
    }

    // The compiler names a file-local type <FileName>F{hash of the file path}__Name.
    // The hash differs between machines, so keep only the name.
    static string RemoveFileLocalPrefix(string name)
    {
        if (name[0] != '<')
        {
            return name;
        }

        var index = name.IndexOf(">F", StringComparison.Ordinal);
        if (index == -1)
        {
            return name;
        }

        index += 2;
        var hashStart = index;
        while (index < name.Length &&
               name[index] is >= '0' and <= '9' or >= 'A' and <= 'F')
        {
            index++;
        }

        if (index == hashStart ||
            string.CompareOrdinal(name, index, "__", 0, 2) != 0)
        {
            return name;
        }

        return name.Substring(index + 2);
    }

    // IAsyncEnumerable is matched by name since it is not in netstandard2.0 or .NET Framework
    static bool IsEnumerable(Type type)
    {
        if (!type.IsGenericType)
        {
            return false;
        }

        var definition = type.GetGenericTypeDefinition();
        return definition == typeof(IEnumerable<>) ||
               definition.FullName == "System.Collections.Generic.IAsyncEnumerable`1";
    }

    // C# uses <>f__AnonymousType0, and VB uses VB$AnonymousType_0
    static bool IsAnonType(string name) =>
        name.Contains(">f__AnonymousType") ||
        name.StartsWith("VB$AnonymousType", StringComparison.Ordinal);
}