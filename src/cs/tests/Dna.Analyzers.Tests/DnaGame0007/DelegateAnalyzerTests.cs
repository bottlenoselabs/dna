// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0007;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0007;

public sealed class DelegateAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static System.Func<int>? s_f; }", 1)]
    [InlineData("delegate void D();", 1)]
    [InlineData("static class C { static void M() { System.Action a = static () => { }; a(); } }", 2)]
    public async Task GivenCodeWithDelegates_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new DelegateAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0007", x.Id));
    }
}
