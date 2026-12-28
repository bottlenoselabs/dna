// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class PluginStateGeneratorTests
{
    private const string Source = """
        using bottlenoselabs.Dna.Framework;
        using bottlenoselabs.Dna.Runtime;

        namespace Tool;

        internal enum Kind
        {
            Command
        }

        internal struct Line
        {
            public Kind Kind;
            public int Number;
            public bool IsShown;
        }

        [System.Runtime.CompilerServices.InlineArray(4)]
        internal struct LastLines
        {
            private Line _first;
        }

        internal struct Tab
        {
            public int Order;
        }

        [ArrayFixed<Tab>(3)]
        internal partial struct Tabs;

        internal partial struct ToolState : IPluginState
        {
            public const int WindowCount = 7;

            public ArrayBounded<Line> Lines;
            public ArrayBoundedInline<Line, LastLines> LastLines;
            public Tabs Tabs;
            public bool IsOpen;
            public long Selected;
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x)),
        MetadataReference.CreateFromFile(typeof(IPluginState).Assembly.Location)
    ];

    [Fact]
    public void GivenAPluginState_WhenTheCodeIsGenerated_ThenItHasTheHashOfItsLayout()
    {
        Assert.Contains("partial struct ToolState", Generate(Source), StringComparison.Ordinal);
        Assert.Contains("public static ulong LayoutHash => 0x", Generate(Source), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("namespace Tool;", "// A comment\nnamespace Tool;")]
    [InlineData("public bool IsOpen;", "public bool IsOpen;\n    public readonly int GetCount() => 1;")]
    [InlineData("public bool IsOpen;", "public bool IsOpen;\n    public static int Count;")]
    public void GivenAPluginState_WhenAChangeLeavesItsLayout_ThenItsHashStaysTheSame(string before, string after)
    {
        Assert.Equal(Generate(Source), Generate(Source.Replace(before, after, StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("public bool IsOpen;", "public bool IsOpen;\n    public bool IsNew;")]
    [InlineData("public bool IsOpen;", "public bool IsShut;")]
    [InlineData("public long Selected;", "public double Selected;")]
    [InlineData("WindowCount = 7", "WindowCount = 8")]
    [InlineData("InlineArray(4)", "InlineArray(5)")]
    [InlineData("ArrayFixed<Tab>(3)", "ArrayFixed<Tab>(4)")]
    [InlineData("ArrayFixed<Tab>(3)", "ArrayFixed<Line>(3)")]
    [InlineData("public int Order;", "public float Order;")]
    [InlineData("internal enum Kind", "internal enum Kind : byte")]
    [InlineData("Command", "Result, Command")]
    [InlineData("public bool IsShown;", "public bool IsShown;\n    public bool IsNew;")]
    [InlineData("internal struct Line", "[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]\ninternal struct Line")]
    public void GivenAPluginState_WhenItsLayoutChanges_ThenItsHashChanges(string before, string after)
    {
        Assert.NotEqual(Generate(Source), Generate(Source.Replace(before, after, StringComparison.Ordinal)));
    }

    private static string Generate(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
        var compilation = CSharpCompilation.Create("Tool", [syntaxTree], References, options);
        _ = CSharpGeneratorDriver.Create(new PluginStateGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var generated, out _, TestContext.Current.CancellationToken);
        Assert.Empty(generated.GetDiagnostics(TestContext.Current.CancellationToken).Where(static x => x.Severity == DiagnosticSeverity.Error));
        return generated.SyntaxTrees.Last().ToString();
    }
}
