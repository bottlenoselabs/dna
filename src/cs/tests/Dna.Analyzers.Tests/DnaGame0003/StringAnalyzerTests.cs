// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0003;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0003;

public sealed class StringAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static int M() { var s = \"a\"; return s.Length; } }", 2)]
    [InlineData("static class C { static int M(int a) => $\"{a}\".Length; }", 1)]
    [InlineData("static class C { static int M(int a) => nameof(a).Length; }", 1)]
    [InlineData("static class C { static int M(int a) => a.ToString().Length; }", 1)]
    [InlineData("struct S { public override string ToString() => nameof(S); }", 2)]
    [InlineData("sealed class A : System.Attribute { public A(string name) { var copy = name; } }", 1)]
    [InlineData("sealed class A : System.Attribute { public int M() => nameof(A).Length; }", 1)]
    [InlineData("readonly struct S(string name) { }", 1)]
    [InlineData("readonly struct S { public S(string name) { } }", 1)]
    public async Task GivenCodeWithStrings_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new StringAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0003", x.Id));
    }

    [Theory]
    [InlineData("sealed class A(string name) : System.Attribute { public string Name { get; } = name; }")]
    [InlineData("sealed class A : System.Attribute { public A(string name) { } public string? Name { get; set; } }")]
    [InlineData("class B : System.Attribute { } sealed class A(string name) : B { }")]
    public async Task GivenAnAttributeThatDeclaresAString_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new StringAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
