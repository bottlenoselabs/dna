// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0010;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0010;

public sealed class ThrowAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static void M() => throw new System.InvalidOperationException(); }", 1)]
    public async Task GivenAThrow_WhenTheCodeIsAnalyzed_ThenItHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new ThrowAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0010", x.Id));
    }
}
