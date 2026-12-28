namespace SimpleInfoName;

public static partial class TypeNameConverter
{
    public static string SimpleName(this ParameterInfo parameter) =>
        cache.GetOrAdd(
            parameter,
            _ =>
            {
                var member = SimpleName(parameter.Member);

                // A return parameter
                if (parameter.Position == -1)
                {
                    return $"return of {member}";
                }

                return $"'{parameter.Name}' of {member}";
            });

    static string ParameterList(MethodBase method) =>
        string.Join(", ", method.GetParameters().Select(TypeAndName));

    static string TypeAndName(ParameterInfo parameter)
    {
        var type = parameter.ParameterType;
        string typeName;
        if (type.IsByRef)
        {
            typeName = $"{Modifier(parameter)} {SimpleName(type.GetElementType()!)}";
        }
        else
        {
            typeName = SimpleName(type);
        }

        // The parameters of a DynamicMethod have no name unless one is defined
        if (string.IsNullOrEmpty(parameter.Name))
        {
            return typeName;
        }

        return $"{typeName} {parameter.Name}";
    }

    static string Modifier(ParameterInfo parameter)
    {
        // Neither is a plain ref. Both is a ref with [In, Out]
        if (parameter.IsIn == parameter.IsOut)
        {
            return "ref";
        }

        return parameter.IsIn ? "in" : "out";
    }
}