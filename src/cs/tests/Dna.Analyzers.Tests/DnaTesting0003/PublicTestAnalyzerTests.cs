// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Collections.Immutable;
using bottlenoselabs.Dna.Analyzers.DnaTesting0003;
using Microsoft.CodeAnalysis;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaTesting0003;

public sealed class PublicTestAnalyzerTests
{
    private const string Attributes =
        """
        namespace Xunit
        {
            class FactAttribute : System.Attribute;
            class TheoryAttribute : FactAttribute;
        }
        namespace bottlenoselabs.Dna.Testing
        {
            class FactAttribute : System.Attribute;
            class TheoryAttribute : System.Attribute;
        }
        """;

    [Theory]
    [InlineData("Xunit.Fact", "internal void")]
    [InlineData("Xunit.Fact", "private void")]
    [InlineData("Xunit.Fact", "protected void")]
    [InlineData("Xunit.Fact", "protected internal void")]
    [InlineData("Xunit.Fact", "void")]
    [InlineData("Xunit.Theory", "internal void")]
    [InlineData("bottlenoselabs.Dna.Testing.Fact", "internal void")]
    [InlineData("bottlenoselabs.Dna.Testing.Theory", "internal void")]
    public async Task GivenATestThatIsNotPublic_WhenTheCodeIsAnalyzed_ThenItHasAWarning(string attribute, string declaration)
    {
        var diagnostic = Assert.Single(await RunAsync($"[{attribute}] {declaration}"));

        Assert.Equal("DnaTesting0003", diagnostic.Id);
        Assert.StartsWith("'WhenItRuns_ThenItPasses' is a test, so make it public", diagnostic.GetMessage(null), StringComparison.Ordinal);
        var code = await diagnostic.Location.SourceTree!.GetTextAsync(TestContext.Current.CancellationToken);
        Assert.Equal("WhenItRuns_ThenItPasses", code.ToString(diagnostic.Location.SourceSpan));
    }

    [Theory]
    [InlineData("[Xunit.Fact] public void")]
    [InlineData("[Xunit.Theory] public void")]
    [InlineData("[System.Obsolete] internal void")]
    [InlineData("internal void")]
    public async Task GivenAPublicTestOrAnotherMethod_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string declaration)
    {
        Assert.Empty(await RunAsync(declaration));
    }

    private static Task<ImmutableArray<Diagnostic>> RunAsync(string declaration)
    {
        return AnalyzerRunner.RunAsync(new PublicTestAnalyzer(), $"{Attributes} class C {{ {declaration} WhenItRuns_ThenItPasses() {{ }} }}");
    }
}
