// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0011;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0011;

public sealed class NewAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static void M() => throw new System.InvalidOperationException(); }", 1)]
    [InlineData("struct S { static bool M() { var b = new System.Text.StringBuilder(); return b.Length > 0; } }", 1)]
    public async Task GivenCodeThatMakesAnObject_WhenTheCodeIsAnalyzed_ThenItHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new NewAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0011", x.Id));
    }
}
