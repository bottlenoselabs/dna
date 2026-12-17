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
    [InlineData("using static System.MathF; static class C { static float M(float a) => Acos(a); }", 1)]
    [InlineData("using System.Numerics; static class C { static Quaternion M(float a) => Quaternion.Slerp(Quaternion.CreateFromAxisAngle(Vector3.UnitY, a), Quaternion.CreateFromYawPitchRoll(a, a, a), 0.5f); }", 3)]
    [InlineData("using System.Numerics; static class C { static Matrix4x4 M(float a) => Matrix4x4.CreateRotationX(a) * Matrix4x4.CreateFromAxisAngle(Vector3.UnitY, a) * Matrix4x4.CreatePerspectiveFieldOfView(a, 1, 0.1f, 100); }", 3)]
    [InlineData("using System.Numerics; static class C { static Matrix3x2 M(float a) => Matrix3x2.CreateRotation(a, Vector2.One); }", 1)]
    public async Task FindsIt(
        string code,
        int count)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new MathFunctionAnalyzer(), code);

        Assert.Equal(count, diagnostics.Length);
        Assert.All(diagnostics, x => Assert.Equal("DnaGame0016", x.Id));
    }

    [Theory]
    [InlineData("static class C { static float M(float a) => System.MathF.Sqrt(a) + System.MathF.Abs(a) + System.MathF.Floor(a) + System.MathF.Round(a); }")]
    [InlineData("static class C { static float M(float a, float b) => float.Lerp(a, b, 0.5f) + float.Max(a, b) + float.Hypot(a, b); }")]
    [InlineData("static class C { static int M(uint a) => System.Numerics.BitOperations.Log2(a) + int.Log2(4); }")]
    [InlineData("using System.Numerics; static class C { static Matrix4x4 M(Quaternion a) => Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(a)) * Matrix4x4.CreateTranslation(1, 2, 3) * Matrix4x4.CreateLookAt(Vector3.Zero, Vector3.UnitZ, Vector3.UnitY); }")]
    [InlineData("using System.Numerics; static class C { static Quaternion M(Quaternion a, Quaternion b) => Quaternion.Lerp(a, b, 0.5f) * Quaternion.Inverse(a); }")]
    [InlineData("static class Maths { public static float Sin(float a) => a; } static class C { static float M(float a) => Maths.Sin(a); }")]
    public async Task IgnoresFunctionsThatAreTheSameEverywhere(string code)
    {
        var diagnostics = await AnalyzerRunner.RunAsync(new MathFunctionAnalyzer(), code);

        Assert.Empty(diagnostics);
    }
}
