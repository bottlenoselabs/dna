// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using bottlenoselabs.Dna.Analyzers.DnaGame0016;

namespace bottlenoselabs.Dna.Analyzers.Tests.DnaGame0016;

public sealed class MathFunctionAnalyzerTests
{
    [Theory]
    [InlineData("static class C { static float M(float a) => System.MathF.Sin(a); }", 1)]
    [InlineData("static class C { static double M(double a) => System.Math.Atan2(a, 1) + System.Math.Pow(a, 2); }", 2)]
    [InlineData("static class C { static float M(float a) => float.Tan(a) * float.Exp(a); }", 2)]
    [InlineData("static class C { static double M(double a) => double.Log(a, 2) + double.Cbrt(a); }", 2)]
    [InlineData("static class C { static float M(float a) { var (s, c) = System.MathF.SinCos(a); return s + c; } }", 1)]
    [InlineData("static class C { static float M(float a, float b) => float.Lerp(a, b, 0.5f) + (float)double.Lerp(a, b, 0.5); }", 2)]
    [InlineData("static class C { static float M(float a) => float.MultiplyAddEstimate(a, a, a) + float.ReciprocalEstimate(a) + float.ReciprocalSqrtEstimate(a); }", 3)]
    [InlineData("static class C { static float M(float a) => float.MinNative(a, 1) + float.MaxNative(a, 1) + float.ClampNative(a, 0, 1) + float.ConvertToIntegerNative<int>(a); }", 4)]
    [InlineData("static class C { static float M(float a) => System.MathF.ReciprocalEstimate(a) + (float)System.Math.ReciprocalSqrtEstimate(a); }", 2)]
    [InlineData("using static System.MathF; static class C { static float M(float a) => Acos(a); }", 1)]
    public async Task GivenMathFunctionsThatAreNotTheSameEverywhere_WhenTheCodeIsAnalyzed_ThenEachUseHasAWarning(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new MathFunctionAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0016", x.Id));
    }

    [Theory]
    [InlineData("static class C { static float M(float a) => System.MathF.Sqrt(a) + System.MathF.Abs(a) + System.MathF.Floor(a) + System.MathF.Round(a); }")]
    [InlineData("static class C { static float M(float a, float b) => float.Max(a, b) + float.Hypot(a, b); }")]
    [InlineData("static class C { static int M(uint a) => System.Numerics.BitOperations.Log2(a) + int.Log2(4); }")]
    [InlineData("static class Maths { public static float Sin(float a) => a; } static class C { static float M(float a) => Maths.Sin(a); }")]
    public async Task GivenFunctionsThatAreTheSameEverywhere_WhenTheCodeIsAnalyzed_ThenThereIsNoWarning(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new MathFunctionAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
