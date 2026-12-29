// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0023;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0023;

public sealed class RandomNumberAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static int M() => System.Random.Shared.Next(); }", "Random.Next")]
    [InlineData("static class C { static float M() => new System.Random(5).NextSingle(); }", "Random.NextSingle")]
    [InlineData("static class C { static void M(System.Random random, System.Span<int> items) => random.Shuffle(items); }", "Random.Shuffle")]
    [InlineData("static class C { static System.Guid M() => System.Guid.NewGuid(); }", "Guid.NewGuid")]
    [InlineData("static class C { static System.Guid M() => System.Guid.CreateVersion7(); }", "Guid.CreateVersion7")]
    [InlineData("static class C { static int M() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(6); }", "RandomNumberGenerator.GetInt32")]
    public async Task GivenACallToDotNetsRandomNumbers_WhenTheCodeIsAnalyzed_ThenItHasOneWarningWithItsName(
        string code,
        string name)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new RandomNumberAnalyzer(), code);

        var diagnostic = Assert.Single(diagnostics);
        Assert.Equal("DnaGame0023", diagnostic.Id);
        Assert.StartsWith($"'{name}'", diagnostic.GetMessage(null), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("struct Random { public int Next() => 1; } static class C { static int M(Random random) => random.Next(); }")]
    [InlineData("static class C { static bool M(System.Guid a, System.ReadOnlySpan<byte> bytes) => a.Equals(new System.Guid(bytes)); }")]
    public async Task GivenCodeWithoutDotNetsRandomNumbers_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new RandomNumberAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
