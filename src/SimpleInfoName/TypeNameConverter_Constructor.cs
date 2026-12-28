// Suppress AOT warnings - this library requires type metadata to be preserved
#pragma warning disable IL2072 // Target parameter doesn't have matching annotations

namespace SimpleInfoName;

public static partial class TypeNameConverter
{
    public static string SimpleName(this ConstructorInfo constructor) =>
        cache.GetOrAdd(
            constructor,
            _ =>
            {
                var declaringType = SimpleName(constructor.DeclaringType!);

                if (constructor.IsStatic)
                {
                    return $"{declaringType}.cctor()";
                }

                return $"{declaringType}.ctor({ParameterList(constructor)})";
            });
}