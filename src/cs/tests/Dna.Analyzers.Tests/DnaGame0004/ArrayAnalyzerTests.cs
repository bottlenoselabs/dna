// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0004;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0004;

public sealed class ArrayAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static int[] M() => new int[1]; }", 2)]
    [InlineData("static class C { static int M(params int[] a) => a.Length; static int N() => M(1, 2); }", 2)]
    public async Task GivenCodeWithArrays_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new ArrayAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0004", x.Id));
    }
}
