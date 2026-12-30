// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using bottlenoselabs.Dna.Analyzers.DnaTesting0002;
using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaTesting0002;

public sealed class CollectionDefinitionAnalyzerTests
{
    private const string Attributes =
        """
        namespace Xunit
        {
            class CollectionAttribute : System.Attribute
            {
                public CollectionAttribute(string name) { }
                public CollectionAttribute(System.Type definition) { }
            }
            class CollectionDefinitionAttribute(string name) : System.Attribute
            {
                public bool DisableParallelization { get; set; }
            }
        }
        namespace Other
        {
            class CollectionAttribute(string name) : System.Attribute;
            class NamesAttribute(params string[] names) : System.Attribute;
        }
        """;

    [Fact]
    public async Task GivenACollectionWithoutADefinition_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning()
    {
        var diagnostics = await RunAsync("[Xunit.Collection(\"Gpu\")] class A; [Xunit.Collection(\"Gpu\")] class B;");

        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic => Assert.Equal("DnaTesting0002", diagnostic.Id));
        Assert.Contains("for 'Gpu'", diagnostics[0].GetMessage(null), StringComparison.Ordinal);
        var code = await diagnostics[0].Location.SourceTree!.GetTextAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Xunit.Collection(\"Gpu\")", code.ToString(diagnostics[0].Location.SourceSpan));
    }

    [Theory]
    [InlineData("[Xunit.Collection(\"GC\")] [Xunit.CollectionDefinition(nameof(System.GC), DisableParallelization = true)] class A;")]
    [InlineData("[Xunit.Collection(\"GC\")] class A; [Xunit.CollectionDefinition(\"GC\", DisableParallelization = true)] class B;")]
    public async Task GivenACollectionThatIsKeptApart_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        Assert.Empty(await RunAsync(code));
    }

    [Theory]
    [InlineData("\"Memory\", DisableParallelization = true")]
    [InlineData("\"Gpu\"")]
    [InlineData("\"Gpu\", DisableParallelization = false")]
    public async Task GivenADefinitionThatDoesNotKeepTheCollectionApart_WhenTheCodeIsAnalyzed_ThenThereIsAWarning(string definition)
    {
        Assert.Single(await RunAsync($"[Xunit.Collection(\"Gpu\")] [Xunit.CollectionDefinition({definition})] class A;"));
    }

    [Theory]
    [InlineData("[Xunit.Collection(typeof(string))] class A;")]
    [InlineData("[Other.Collection(\"Gpu\")] class A;")]
    [InlineData("[Other.Names(\"Gpu\", \"Memory\")] class A;")]
    [InlineData("class A;")]
    public async Task GivenAClassThatNamesNoCollection_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        Assert.Empty(await RunAsync(code));
    }

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string code)
    {
        return AnalyzerRunner.RunAsync(new CollectionDefinitionAnalyzer(), $"{Attributes} {code}");
    }
}
