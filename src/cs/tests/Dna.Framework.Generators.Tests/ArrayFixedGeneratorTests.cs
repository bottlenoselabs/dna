// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace bottlenoselabs.Dna.Framework.Generators.Tests;

public sealed class ArrayFixedGeneratorTests
{
    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(x => MetadataReference.CreateFromFile(x))
    ];

    [Fact]
    public void WhenAFixedArrayIsGenerated_ThenItHasItsItems()
    {
        const string source = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            public struct Item
            {
                public int Weight;
            }

            [ArrayFixed<Item>(Count)]
            internal partial struct Slots
            {
                public const int Count = 4 * 2;

                public static int GetLastWeight(ref Slots slots)
                {
                    System.Span<Item> items = slots;
                    return items[0].Weight + slots[Count - 1].Weight;
                }
            }
            """;

        var (diagnostics, generated) = Generate(source);

        Assert.Empty(diagnostics);
        Assert.Contains("InlineArray(8)", Assert.Single(generated), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenArraysInsideOtherTypes_WhenTheyAreGenerated_ThenEachHasItsItems()
    {
        const string source = """
            using bottlenoselabs.Dna.Framework;

            namespace Game;

            internal static partial class Bags
            {
                [ArrayFixed<int>(2)]
                internal partial struct Slots;

                public static int GetLast(Slots slots) => slots[1];

                internal static partial class Inner
                {
                    [ArrayFixed<int>(5)]
                    internal partial struct Slots;

                    public static int GetLast(Slots slots) => slots[4];
                }
            }

            internal partial struct Chest<T>
            {
                [ArrayFixed<int>(3)]
                internal partial struct Slots;

                public static int GetLast(Slots slots) => slots[2];
            }

            internal partial record struct Pouch(int Weight)
            {
                [ArrayFixed<int>(3)]
                internal partial struct Slots;

                public static int GetLast(Slots slots) => slots[2];
            }

            [ArrayFixed<int>(4)]
            internal partial struct Slots<T>
            {
                public static int GetLast(Slots<T> slots) => slots[3];
            }
            """;

        var (diagnostics, generated) = Generate(source);

        Assert.Empty(diagnostics);
        Assert.Equal(5, generated.Length);
    }

    [Fact]
    public void GivenAnItemInAnotherNamespace_WhenTheArrayIsGenerated_ThenItsItemIsFound()
    {
        const string source = """
            using bottlenoselabs.Dna.Framework;
            using Items;

            namespace Items
            {
                public struct Item
                {
                    public int Weight;
                }
            }

            namespace Game
            {
                [ArrayFixed<Item>(2)]
                internal partial struct Slots;
            }
            """;

        var (diagnostics, generated) = Generate(source);

        Assert.Empty(diagnostics);
        _ = Assert.Single(generated);
    }

    [Theory]
    [InlineData("namespace Game;", "@event")]
    [InlineData("namespace @event;", "Pockets")]
    [InlineData("namespace Game;", "slots")]
    [InlineData("", "Pockets")]
    public void GivenUnusualNames_WhenTheArraysAreGenerated_ThenEachHasItsItems(string inNamespace, string name)
    {
        var source = $$"""
            {{inNamespace}}

            [bottlenoselabs.Dna.Framework.ArrayFixed<int>(2)]
            internal partial struct {{name}};

            [bottlenoselabs.Dna.Framework.ArrayFixed<int>(3)]
            internal partial struct Slots;

            internal static class Uses
            {
                public static int GetLast({{name}} one, Slots two) => one[1] + two[2];
            }
            """;

        var (diagnostics, generated) = Generate(source);

        Assert.Empty(diagnostics);
        Assert.Equal(2, generated.Length);
    }

    [Theory]
    [InlineData("struct", "CS0260")]
    [InlineData("partial record struct", "CS9259")]
    public void GivenAStructThatCannotBeAnArray_WhenItIsGenerated_ThenItIsAnError(string declaration, string id)
    {
        var (diagnostics, _) = Generate($"namespace Game; [bottlenoselabs.Dna.Framework.ArrayFixed<int>(2)] internal {declaration} Slots;");

        Assert.Contains(id, diagnostics.Select(static x => x.Id));
    }

    private static (ImmutableArray<Diagnostic> Diagnostics, string[] Generated) Generate(string source)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var compilation = CSharpCompilation.Create("Game", [syntaxTree], References, options);
        var driver = CSharpGeneratorDriver.Create(new ArrayFixedGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var output, out var generatorDiagnostics, TestContext.Current.CancellationToken);
        var diagnostics = generatorDiagnostics
            .Concat(output.GetDiagnostics(TestContext.Current.CancellationToken))
            .Where(static x => x.Severity >= DiagnosticSeverity.Warning)
            .ToImmutableArray();
        return (diagnostics, [.. driver.GetRunResult().GeneratedTrees.Select(static x => x.ToString())]);
    }
}
