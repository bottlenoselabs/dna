// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0017;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0017;

public sealed class NumericsAnalyzerTests
{
    [Theory]
    [InlineData("struct S { System.Numerics.Vector3 _position; }", 1)]
    [InlineData("using System.Numerics; struct S { Matrix4x4 _world; Quaternion _rotation; }", 2)]
    [InlineData("using System.Numerics; static class C { static float M(Vector2 a) => a.X; }", 1)]
    [InlineData("using System.Numerics; static class C { static float M() => Vector4.One.W; }", 2)]
    [InlineData("using System.Numerics; static class C { static bool M(Plane a) => a.D > 0; }", 1)]
    [InlineData("struct S { System.Numerics.Vector<float> _values; }", 1)]
    public async Task GivenNumericsTypesThatAreNotTheSameEverywhere_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new NumericsAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0017", x.Id));
    }

    [Theory]
    [InlineData("static class C { static int M(uint a) => System.Numerics.BitOperations.PopCount(a); }")]
    [InlineData("static class C { static T M<T>(T a) where T : System.Numerics.INumber<T> => a + a; }")]
    [InlineData("struct Vector3 { public float X; } static class C { static float M(Vector3 a) => a.X; }")]
    public async Task GivenCodeThatIsTheSameEverywhere_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new NumericsAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
