// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0015;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0015;

public sealed class ObjectEqualityAnalyzerTests
{
    [Theory]
    [InlineData("struct S { } static class C { static int M(S a) => a.GetHashCode(); }", 1)]
    [InlineData("static class C { static int M(int a) => a.GetHashCode(); }", 1)]
    [InlineData("static class C { static int M<T>(T a) where T : unmanaged => a.GetHashCode(); }", 1)]
    [InlineData("struct S { } static class C { static bool M(S a, S b) => a.Equals(b); }", 1)]
    [InlineData("struct S { } static class C { static bool M(S a, S b) => Equals(a, b); }", 1)]
    [InlineData("struct S { } static class C { static int M(S a, S b) => System.HashCode.Combine(a, b); }", 1)]
    [InlineData("struct S { } static class C { static void M(S a) { var hash = default(System.HashCode); hash.Add(a); } }", 1)]
    public async Task GivenAHashCodeOrAnUntypedComparison_WhenTheCodeIsAnalyzed_ThenItHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new ObjectEqualityAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0015", x.Id));
    }

    [Theory]
    [InlineData("static class C { static bool M(int a, int b) => a == b && a.Equals(b); }")]
    [InlineData("static class C { static bool M<T>(T a, T b) where T : System.IEquatable<T> => a.Equals(b); }")]
    [InlineData("struct S { public int GetHashCode(int seed) => seed; } static class C { static int M(S a) => a.GetHashCode(1); }")]
    public async Task GivenATypedComparisonOrAnOwnHashFunction_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new ObjectEqualityAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
