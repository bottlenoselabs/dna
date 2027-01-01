// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class UsesOnlyArgumentsAnalyzerTests
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x))
    ];

    [Theory]
    [InlineData("public float Get() { return _value; }")]
    [InlineData("public void Set(float value) { _value = value; }")]
    [InlineData("public float Get() { return Math.Max(Vector2.Zero.X, Most); }")]
    [InlineData("public void Clear() { _items.Clear(); }")]
    [InlineData("public static Gust Create(int count) { return new Gust { _items = ArrayBounded.Create<int>(Memory.Allocator, count) }; }")]
    [InlineData("public bool IsAt(Entity entity) { return entity == _entity; }")]
    [InlineData("public float Get() { return Other.Half(_value); }")]
    [InlineData("private static void Count() { Other.Count++; }")]
    [InlineData("private int _count = 1; public Gust(int count) { _count += count; }")]
    [InlineData("private static readonly string Name = \"Gust\"; public string Get() { return Name; }")]
    [InlineData("public int Count<T>(ArrayBounded<T> items) where T : unmanaged { return items.Count; }")]
    [InlineData("public ulong Get(ReadOnlySpan<byte> name) { return Utf8.GetHash(name); }")]
    public async Task WhenAFunctionUsesOnlyWhatItIsGiven_ThenThereIsNoError(string members)
    {
        var diagnostics = await Analyze("[UsesOnlyArguments]", members);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("public void Use() { Other.Count++; }", "Gust.Use()", "uses static state")]
    [InlineData("internal void Use() { Other.Count++; }", "Gust.Use()", "uses static state")]
    [InlineData("public int Use() { return Other.Count; }", "Gust.Use()", "uses static state")]
    [InlineData("public int Use() { return Other.Kept.Count; }", "Gust.Use()", "uses static state")]
    [InlineData("public int Use() { return Other.KeptToo.Count; }", "Gust.Use()", "uses static state")]
    [InlineData("public void Use(Entity entity) { entity.Get<Speed>().Value = 1; }", "Gust.Use(Entity)", "uses the world's entities")]
    [InlineData("public float Use(World world) { return world.Get<Speed>().Value; }", "Gust.Use(World)", "uses the world's entities")]
    [InlineData("public void Use(Entity entity) { entity.Destroy(); }", "Gust.Use(Entity)", "uses the world's entities")]
    [InlineData("public void Use(Action action) { action(); }", "Gust.Use(Action)", "has code that can't be followed")]
    [InlineData("public int Use => Other.Count;", "Gust.Use.get", "uses static state")]
    [InlineData("public static Gust operator +(Gust gust, int count) { Other.Count++; return gust; }", "Gust.operator +(Gust, int)", "uses static state")]
    [InlineData("public Gust(int count) { Other.Count = count; }", "Gust.Gust(int)", "uses static state")]
    [InlineData("private int _count = Other.Count; public Gust(int count) { }", "Gust.Gust(int)", "uses static state")]
    [InlineData("void IDisposable.Dispose() { Other.Count++; }", "Gust.IDisposable.Dispose()", "uses static state")]
    [InlineData("public static readonly int Kept = Other.Count++;", "Gust", "uses static state")]
    [InlineData("public static readonly float Kept = new Finder();", "Gust", "uses static state")]
    [InlineData("public T Use<T>() { return Held<T>.Value; } private static class Held<T> { public static readonly T Value; }", "Gust.Use<T>()", "uses static state")]
    [InlineData("static Gust() { Other.Count++; }", "Gust", "uses static state")]
    [InlineData("public void Use() { Other.Inline[0] = 1; }", "Gust.Use()", "uses static state")]
    public async Task WhenAFunctionUsesMore_ThenItIsAnError(
        string members,
        string function,
        string what)
    {
        var diagnostics = await Analyze("[UsesOnlyArguments]", members);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal(UsesOnlyArgumentsAnalyzer.Id, diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("'Gust' is marked with [UsesOnlyArguments], but '" + function + "' " + what, diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("public void Use() { Deeper(); } private void Deeper() { Other.Count++; }", "Other.Count")]
    [InlineData("public int Use() { return Other.Kept.Count; }", "Other.Kept")]
    [InlineData("private int _count = Other.Count; public Gust(int count) { }", "Other.Count")]
    [InlineData("private int _count = new int[1].Length; public Gust(int count) { }", "new int[1]")]
    public async Task GivenCodeThatAFunctionRuns_WhenThatUsesMore_ThenTheErrorIsThere(string members, string place)
    {
        var diagnostics = await Analyze("[UsesOnlyArguments]", members);

        var diagnostic = Assert.Single(diagnostics);
        var tree = diagnostic.Location.SourceTree!;
        var text = await tree.GetTextAsync(TestContext.Current.CancellationToken);
        Assert.Equal(place, text.ToString(diagnostic.Location.SourceSpan));
    }

    [Theory]
    [InlineData("ICounting", "ICounting.Count()")]
    [InlineData("IReleasing", "IReleasing.IDisposable.Dispose()")]
    public async Task GivenAnInterfaceWithCode_WhenThatUsesMore_ThenItIsAnError(string name, string function)
    {
        var diagnostics = await Analyze("[UsesOnlyArguments]", string.Empty, " : " + name);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("'" + function + "' uses static state", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenAnInterfaceOfDotNetWithCode_WhenATypeHasIt_ThenThereIsNoError()
    {
        var diagnostics = await Analyze("[UsesOnlyArguments]", "public static Gust operator ++(Gust gust) { return gust; }", " : System.Numerics.IIncrementOperators<Gust>");

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task GivenAGenericType_WhenItGivesAwayItsOwnTypeArgument_ThenThereIsNoError()
    {
        const string pile = "namespace Engine; [bottlenoselabs.Dna.Framework.UsesOnlyArguments] public struct Pile<T> where T : System.IComparable<T> { public void Sort(System.Span<T> items) { System.MemoryExtensions.Sort(items); } }";

        var diagnostics = await Analyze("[UsesOnlyArguments]", string.Empty, string.Empty, pile);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task GivenATypeInsideAGenericOne_WhenItGivesAwayTheOuterTypeArgument_ThenItIsAnError()
    {
        const string outer = "namespace Engine; public struct Outer<T> where T : System.IComparable<T> { [bottlenoselabs.Dna.Framework.UsesOnlyArguments] public struct Inner { public void Sort(System.Span<T> items) { System.MemoryExtensions.Sort(items); } } }";

        var diagnostics = await Analyze("[UsesOnlyArguments]", string.Empty, string.Empty, outer);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Contains("'Outer<T>.Inner.Sort(Span<T>)' has code that can't be followed", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GivenGeneratedCode_WhenItUsesMore_ThenItIsAnError()
    {
        const string generated = "// <auto-generated/>\nnamespace Engine; internal static class Made { public static void Count() { Other.Count++; } }";

        var diagnostics = await Analyze("[UsesOnlyArguments]", "public void Use() { Made.Count(); }", string.Empty, generated);

        _ = Assert.Single(diagnostics);
    }

    [Fact]
    public async Task GivenAWarningThatIsOff_WhenAFunctionUsesMore_ThenItIsStillAnError()
    {
        var diagnostics = await Analyze("#pragma warning disable DnaEntities0004\n[UsesOnlyArguments]", "public void Use() { Other.Count++; }");

        var diagnostic = Assert.Single(diagnostics);
        Assert.False(diagnostic.IsSuppressed);
    }

    [Fact]
    public async Task GivenACoreLibraryWithoutAStrongName_WhenAFunctionCallsIt_ThenThereIsNoError()
    {
        const string library = """
            namespace System
            {
                public class Object;

                public abstract class ValueType;

                public abstract class Attribute;

                public struct Void;

                public struct Int32;

                public static class Math
                {
                    public static int Max(int left, int right)
                    {
                        return left;
                    }
                }
            }
            """;
        const string engine = """
            namespace bottlenoselabs.Dna.Framework
            {
                public sealed class UsesOnlyArgumentsAttribute : System.Attribute;

                [UsesOnlyArguments]
                public struct Gust
                {
                    public int Get(int count)
                    {
                        return System.Math.Max(count, 1);
                    }
                }
            }
            """;
        var core = Compile("System.Private.CoreLib", [library], []);
        var compilation = Compile("Some.Engine", [engine], [core.ToMetadataReference()]);

        var diagnostics = await Analyze(compilation);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task GivenATypeWithoutTheMark_WhenItUsesMore_ThenThereIsNoError()
    {
        var diagnostics = await Analyze(string.Empty, "public void Use() { Other.Count++; }");

        Assert.Empty(diagnostics);
    }

    private static Task<ImmutableArray<Diagnostic>> Analyze(string mark, string members)
    {
        var bases = members.Contains("IDisposable", StringComparison.Ordinal) ? " : IDisposable" : string.Empty;
        return Analyze(mark, members, bases);
    }

    private static Task<ImmutableArray<Diagnostic>> Analyze(
        string mark,
        string members,
        string bases,
        params string[] others)
    {
        var source = $$"""
            using System;
            using bottlenoselabs.Dna.Framework;

            namespace Engine;

            public struct Speed
            {
                public float Value;
            }

            public interface ICounting
            {
                void Count()
                {
                    Other.Count++;
                }
            }

            public interface IReleasing : IDisposable
            {
                void IDisposable.Dispose()
                {
                    Other.Count++;
                }
            }

            public struct Finder
            {
                public static implicit operator float(Finder finder)
                {
                    return Other.Count++;
                }
            }

            [System.Runtime.CompilerServices.InlineArray(4)]
            internal struct Four
            {
                private int _first;
            }

            internal static class Other
            {
                public static readonly string Name = "Other";
                public static readonly ArrayBoundedInline<int, Four> Inline;
                public static readonly ArrayBounded<int> Kept;
                public static int Count;

                public static ArrayBounded<int> KeptToo { get; }

                public static float Half(float value)
                {
                    return value / 2;
                }
            }

            {{mark}}
            public struct Gust{{bases}}
            {
                private const float Most = 4;

                private float _value;
                private Entity _entity;
                private ArrayBounded<int> _items;

                {{members}}
            }
            """;
        return Analyze(Compile("Some.Engine", [source, .. others], References));
    }

    private static Task<ImmutableArray<Diagnostic>> Analyze(CSharpCompilation compilation)
    {
        return compilation.WithAnalyzers([new UsesOnlyArgumentsAnalyzer()]).GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }

    private static CSharpCompilation Compile(
        string name,
        string[] files,
        IEnumerable<MetadataReference> references)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var trees = files.Select(file => CSharpSyntaxTree.ParseText(file, parseOptions, cancellationToken: TestContext.Current.CancellationToken));
        var compilation = CSharpCompilation.Create(
            name,
            trees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        Assert.DoesNotContain(compilation.GetDiagnostics(TestContext.Current.CancellationToken), static x => x.Severity == DiagnosticSeverity.Error);
        return compilation;
    }
}
