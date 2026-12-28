// ReSharper disable UnusedParameter.Local

using System.Reflection.Emit;

public class Tests
{
    [Fact]
    public Task WithOneGeneric() =>
        Verify(typeof(Dictionary<string, ConcurrentDictionary<string, string>>).SimpleName());

    [Fact]
    public Task Simple() =>
        Verify(typeof(string).SimpleName());

    [Fact]
    public Task TryGetSimpleName()
    {
        var result = typeof(string).TryGetSimpleName(out var name);
        Assert.True(result);
        return Verify(name);
    }

    [Fact]
    public Task GenericTypeDefinition() =>
        Verify(typeof(IEnumerable<>).SimpleName());

    [Fact]
    public Task GenericArguments()
    {
        var type = typeof(IEnumerable<>)
            .GetGenericArguments()
            .First();
        return Verify(type.SimpleName());
    }

    [Fact]
    public Task Nested() =>
        Verify(typeof(TargetWithNested).SimpleName());

    [Fact]
    public Task Nullable() =>
        Verify(typeof(int?).SimpleName());

    [Theory]
    [InlineData(typeof(object), "object")]
    [InlineData(typeof(string), "string")]
    [InlineData(typeof(bool), "bool")]
    [InlineData(typeof(bool?), "bool?")]
    [InlineData(typeof(char), "char")]
    [InlineData(typeof(char?), "char?")]
    [InlineData(typeof(sbyte), "sbyte")]
    [InlineData(typeof(sbyte?), "sbyte?")]
    [InlineData(typeof(byte), "byte")]
    [InlineData(typeof(byte?), "byte?")]
    [InlineData(typeof(short), "short")]
    [InlineData(typeof(short?), "short?")]
    [InlineData(typeof(ushort), "ushort")]
    [InlineData(typeof(ushort?), "ushort?")]
    [InlineData(typeof(int), "int")]
    [InlineData(typeof(int?), "int?")]
    [InlineData(typeof(uint), "uint")]
    [InlineData(typeof(uint?), "uint?")]
    [InlineData(typeof(long), "long")]
    [InlineData(typeof(long?), "long?")]
    [InlineData(typeof(ulong), "ulong")]
    [InlineData(typeof(ulong?), "ulong?")]
    [InlineData(typeof(nint), "nint")]
    [InlineData(typeof(nint?), "nint?")]
    [InlineData(typeof(nuint), "nuint")]
    [InlineData(typeof(nuint?), "nuint?")]
    [InlineData(typeof(decimal), "decimal")]
    [InlineData(typeof(decimal?), "decimal?")]
    [InlineData(typeof(float), "float")]
    [InlineData(typeof(float?), "float?")]
    [InlineData(typeof(double), "double")]
    [InlineData(typeof(double?), "double?")]
    [InlineData(typeof(Guid), "Guid")]
    [InlineData(typeof(Guid?), "Guid?")]
    [InlineData(typeof(DateTime), "DateTime")]
    [InlineData(typeof(DateTime?), "DateTime?")]
    [InlineData(typeof(DateTimeOffset), "DateTimeOffset")]
    [InlineData(typeof(DateTimeOffset?), "DateTimeOffset?")]
    [InlineData(typeof(TimeSpan), "TimeSpan")]
    [InlineData(typeof(TimeSpan?), "TimeSpan?")]
#if NET8_0_OR_GREATER
    [InlineData(typeof(Int128), "Int128")]
    [InlineData(typeof(Int128?), "Int128?")]
    [InlineData(typeof(Half), "Half")]
    [InlineData(typeof(Half?), "Half?")]
    [InlineData(typeof(Date), "DateOnly")]
    [InlineData(typeof(Date?), "DateOnly?")]
    [InlineData(typeof(Time), "TimeOnly")]
    [InlineData(typeof(Time?), "TimeOnly?")]
#endif
    [InlineData(typeof(Type), "Type")]
    [InlineData(typeof(Uri), "Uri")]
    [InlineData(typeof(Action), "Action")]
    [InlineData(typeof(Exception), "Exception")]
    [InlineData(typeof(ArgumentException), "ArgumentException")]
    [InlineData(typeof(ArgumentNullException), "ArgumentNullException")]
    [InlineData(typeof(ArgumentOutOfRangeException), "ArgumentOutOfRangeException")]
    // Only the well known types above get the `?` shorthand
    [InlineData(typeof(DayOfWeek), "DayOfWeek")]
    [InlineData(typeof(DayOfWeek?), "Nullable<DayOfWeek>")]
    [InlineData(typeof(List<int?>), "List<int?>")]
    public void WellKnownTypes(Type type, string expected) =>
        Assert.Equal(expected, type.SimpleName());

    [Fact]
    public Task Array() =>
        Verify(typeof(int[]).SimpleName());

    [Fact]
    public Task ArrayMulti() =>
        Verify(typeof(int[,]).SimpleName());

    [Fact]
    public Task ArrayNullable() =>
        Verify(typeof(int?[]).SimpleName());

    [Fact]
    public Task List() =>
        Verify(typeof(List<TargetWithNamespace>).SimpleName());

    [Fact]
    public Task Enumerable() =>
        Verify(typeof(IEnumerable<TargetWithNamespace>).SimpleName());

    [Fact]
    public Task Dictionary() =>
        Verify(typeof(Dictionary<string, int>).SimpleName());

    [Fact]
    public Task Dictionary2() =>
        Verify(typeof(Dictionary<IEnumerable<TargetWithNamespace>, IEnumerable<TargetWithNamespace>>).SimpleName());

    [Fact]
    public Task Dynamic() =>
        Verify(new {Name = "foo"}.GetType().SimpleName());

    [Fact]
    public Task RuntimeEnumerable() =>
        Verify(MethodWithYield().GetType().SimpleName());

    [Fact]
    public Task RuntimeEnumerableDynamic() =>
        Verify(MethodWithYieldDynamic().GetType().SimpleName());

    [Fact]
    public Task RuntimeEnumerableWithSelect() =>
        // ReSharper disable once ConditionIsAlwaysTrueOrFalse
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        Verify(MethodWithYield().Select(_ => _ != null).GetType().SimpleName());

    [Fact]
    public Task RuntimeEnumerableDynamicWithSelect() =>
        Verify(MethodWithYieldDynamic().Select(_ => _ != null).GetType().SimpleName());

    [Fact]
    public Task RuntimeEnumerableDynamicWithInnerSelect() =>
        Verify(MethodWithYield().Select(_ => new {X = _.ToString()}).GetType().SimpleName());

    [Fact]
    public Task EnumerableOfArray() =>
        Verify(typeof(IEnumerable<TargetWithNamespace[]>).SimpleName());

    static IEnumerable<TargetWithNamespace> MethodWithYield()
    {
        yield return new();
    }

    static IEnumerable<dynamic> MethodWithYieldDynamic()
    {
        yield return new {X = "1"};
    }

    [Fact]
    public Task ListOfArray() =>
        Verify(typeof(List<TargetWithNamespace[]>).SimpleName());

    [Fact]
    public Task ArrayOfList() =>
        Verify(typeof(List<TargetWithNamespace>[]).SimpleName());

    class TargetWithNested;

    [Fact]
    public Task NestedWithParentGeneric() =>
        Verify(typeof(Parent<int>.Child).SimpleName());

    [Fact]
    public Task NestedWithParentGeneric_Def() =>
        Verify(typeof(Parent<>.Child).SimpleName());

    public class Parent<T>
    {
        public class Child(T value) : Parent<T>
        {
            public T Value { get; } = value;
        }
    }

    [Fact]
    public Task NestedWithParentGenericTriple() =>
        Verify(typeof(One<int>.Two<string>.Three).SimpleName());

    [Fact]
    public Task NestedWithParentGenericTriple_Def() =>
        Verify(typeof(One<>.Two<>.Three).SimpleName());

    public class One<T>
    {
        public class Two<K> : One<T>
        {
            public class Three(T value) : Two<K>
            {
                public T Value { get; } = value;
            }
        }
    }

    [Fact]
    public Task Constructor() =>
        Verify(typeof(WithConstructor).GetConstructors().First().SimpleName());

    public class WithConstructor;

    [Fact]
    public Task ConstructorAndParam() =>
        Verify(typeof(WithConstructorAndParam).GetConstructors().First().SimpleName());

    public class WithConstructorAndParam
    {
        public WithConstructorAndParam(string param)
        {
        }
    }

    [Theory]
    [InlineData(typeof(int[][,]), "int[][,]")]
    [InlineData(typeof(int[,][]), "int[,][]")]
    [InlineData(typeof(int?[][]), "int?[][]")]
    [InlineData(typeof(List<int[][,]>[,]), "List<int[][,]>[,]")]
    public void ArrayRanks(Type type, string expected) =>
        Assert.Equal(expected, type.SimpleName());

    [Fact]
    public void AnonymousArray()
    {
        var array = new[] {new {X = 1}};
        Assert.Equal("dynamic[]", array.GetType().SimpleName());
        Assert.Equal("List<dynamic[]>", new[] {array}.ToList().GetType().SimpleName());
    }

    [Fact]
    public void NameContainingAnonymousType() =>
        Assert.Equal("Tests.MyAnonymousTypeCache", typeof(MyAnonymousTypeCache).SimpleName());

    class MyAnonymousTypeCache;

    [Theory]
    [InlineData(typeof(FileLocal), "FileLocal")]
    [InlineData(typeof(FileLocal.Nested), "FileLocal.Nested")]
    [InlineData(typeof(FileLocalGeneric<int>), "FileLocalGeneric<int>")]
    [InlineData(typeof(FileLocalGeneric<int>.Nested), "FileLocalGeneric<int>.Nested")]
    [InlineData(typeof(FileLocalList), "FileLocalList")]
    [InlineData(typeof(List<FileLocal>), "List<FileLocal>")]
    public void FileLocalTypes(Type type, string expected) =>
        Assert.Equal(expected, type.SimpleName());

    [Theory]
    [InlineData(typeof(Dictionary<int, string>.Enumerator), "Dictionary<int, string>.Enumerator")]
    [InlineData(typeof(One<int>.Two<string>), "Tests.One<int>.Two<string>")]
    [InlineData(typeof(Outer<int>.Middle.Inner<string>), "Tests.Outer<int>.Middle.Inner<string>")]
    [InlineData(typeof(Outer<>.Middle.Inner<>), "Tests.Outer<T>.Middle.Inner<K>")]
    public void NestedInGeneric(Type type, string expected) =>
        Assert.Equal(expected, type.SimpleName());

    public class Outer<T>
    {
        public class Middle
        {
            public class Inner<K>;
        }
    }

    [Fact]
    public void ByRefParameters()
    {
        var method = typeof(Tests).GetMethod(nameof(MethodWithByRef))!;
        Assert.Equal(
            "Tests.MethodWithByRef(ref int byRef, in Guid? byIn, out List<int> byOut)",
            method.SimpleName());
        Assert.Equal("ref int", method.GetParameters()[0].ParameterType.SimpleName());
    }

    public static void MethodWithByRef(ref int byRef, in Guid? byIn, out List<int> byOut) =>
        byOut = [];

    [Fact]
    public void Pointers()
    {
        Assert.Equal("int*", typeof(int).MakePointerType().SimpleName());
        Assert.Equal("void*", typeof(void).MakePointerType().SimpleName());
        Assert.Equal("List<int>**", typeof(List<int>).MakePointerType().MakePointerType().SimpleName());
    }

#if NET8_0_OR_GREATER

    [Fact]
    public unsafe void FunctionPointers()
    {
        Assert.Equal("delegate*<void>", typeof(delegate*<void>).SimpleName());
        Assert.Equal("delegate*<int, string, bool>", typeof(delegate*<int, string, bool>).SimpleName());
        Assert.Equal("delegate* unmanaged<int*, void>", typeof(delegate* unmanaged<int*, void>).SimpleName());
        Assert.Equal("delegate*<int, void>[]", typeof(delegate*<int, void>[]).SimpleName());
    }

    [Fact]
    public void AsyncIterator()
    {
        Assert.Equal("IAsyncEnumerable<int>", MethodWithAsyncYield().GetType().SimpleName());
        Assert.Equal("IAsyncEnumerable<dynamic>", AsyncYield(new {X = 1}).GetType().SimpleName());
    }

    static async IAsyncEnumerable<int> MethodWithAsyncYield()
    {
        await Task.Yield();
        yield return 1;
    }

    static async IAsyncEnumerable<T> AsyncYield<T>(T value)
    {
        await Task.Yield();
        yield return value;
    }

#endif

    [Fact]
    public void IndexerParameter()
    {
        var indexer = typeof(WithIndexer).GetProperty("Item")!;
        Assert.Equal("'key' of Tests.WithIndexer.Item", indexer.GetIndexParameters()[0].SimpleName());
    }

    public class WithIndexer
    {
        public int this[string key] => key.Length;
    }

    [Fact]
    public void ReturnParameter()
    {
        var method = typeof(string).GetMethod("Trim", [])!;
        Assert.Equal("return of string.Trim()", method.ReturnParameter.SimpleName());
    }

    [Fact]
    public void MethodWithNoDeclaringType()
    {
        var method = new DynamicMethod("Foo", typeof(void), [typeof(int), typeof(string)]);
        Assert.Equal("Module.Foo(int, string)", method.SimpleName());
    }

    [Fact]
    public Task Redirect()
    {
        TypeNameConverter.AddRedirect<From, To>();
        return Verify(typeof(From).SimpleName());
    }

    public class From;

    public class To;
}

file class FileLocal
{
    public class Nested;
}

file class FileLocalGeneric<T>
{
    public class Nested;
}

file class FileLocalList :
    List<int>;

namespace MyNamespace
{
    public class TargetWithNamespace;
}