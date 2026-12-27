// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0013;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0013;

public sealed class FinallyAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static int x; static void M() { try { x = 1; } finally { x = 2; } } }", 1)]
    [InlineData("static class C { static void M(System.IO.Stream s) { using (s) { } } }", 1)]
    [InlineData("static class C { static void M(System.IO.Stream s) { using var t = s; } }", 1)]
    [InlineData("static class C { static readonly System.Threading.Lock l = new(); static void M() { lock (l) { } } }", 1)]
    [InlineData("static class C { static int M(System.Collections.Generic.List<int> l) { var s = 0; foreach (var x in l) { s += x; } return s; } }", 1)]
    [InlineData("ref struct E : System.IDisposable { public int Current => 0; public bool MoveNext() => false; public void Dispose() { } } ref struct Span<T> { public E GetEnumerator() => default; } static class C { static int M(Span<int> l) { var s = 0; foreach (var x in l) { s += x; } return s; } }", 1)]
    public async Task GivenCodeWithAFinally_WhenTheCodeIsAnalyzed_ThenItHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new FinallyAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0013", x.Id));
    }

    [Theory]
    [InlineData("ref struct E { public int Current => 0; public bool MoveNext() => false; } ref struct R { public E GetEnumerator() => default; } static class C { static int M(R r) { var s = 0; foreach (var x in r) { s += x; } return s; } }")]
    [InlineData("static class C { static int M(int[] l) { var s = 0; foreach (var x in l) { s += x; } return s; } }")]
    [InlineData("static class C { static int M(System.Span<int> l) { var s = 0; foreach (var x in l) { s += x; } return s; } }")]
    [InlineData("static class C { static void M(System.Span<int> l) { foreach (ref var x in l) { x++; } } }")]
    [InlineData("static class C { static int M(System.ReadOnlySpan<int> l) { var s = 0; foreach (var x in l) { s += x; } return s; } }")]
    [InlineData("static class C { static void M() { var x = 1; x++; } }")]
    public async Task GivenCodeWithoutAFinally_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new FinallyAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
