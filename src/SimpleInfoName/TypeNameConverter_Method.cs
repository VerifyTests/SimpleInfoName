// Suppress AOT warnings - this library requires type metadata to be preserved
#pragma warning disable IL2072 // Target parameter doesn't have matching annotations

namespace SimpleInfoName;

public static partial class TypeNameConverter
{
    static string SimpleName(this MemberInfo methodBase)
    {
        if (methodBase is ConstructorInfo constructor)
        {
            return SimpleName(constructor);
        }

        if (methodBase is MethodInfo method)
        {
            return SimpleName(method);
        }

        // The parameters of an indexer
        if (methodBase is PropertyInfo property)
        {
            return SimpleName(property);
        }

        throw new InvalidOperationException();
    }

    public static string SimpleName(this MethodInfo method) =>
        cache.GetOrAdd(
            method,
            _ =>
            {
                // Null for a DynamicMethod, which includes a compiled expression
                var declaringType = method.DeclaringType is null
                    ? "Module"
                    : SimpleName(method.DeclaringType);

                return $"{declaringType}.{method.Name}({ParameterList(method)})";
            });
}