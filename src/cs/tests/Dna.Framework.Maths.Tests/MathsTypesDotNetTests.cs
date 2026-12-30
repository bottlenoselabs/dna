// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Numerics = System.Numerics;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MathsTypesDotNetTests
{
    private const float Tolerance = 4e-6f;

    [Fact]
    public void WhenVectorsAreCalculated_ThenTheyAreWhatSystemNumericsGives()
    {
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var (a2, b2, a3, b3, a4, b4, t) = (input.A2, input.B2, input.A3, input.B3, input.A4, input.B4, input.Amount);
            var (n2, n3) = (Vector2.Normalize(b2), Vector3.Normalize(b3));

            AssertClose(Numerics.Vector2.Dot(N(a2), N(b2)), Vector2.Dot(a2, b2));
            AssertClose(N(a2).Length(), a2.Length());
            AssertClose(Numerics.Vector2.Normalize(N(a2)), Vector2.Normalize(a2));
            AssertClose(Numerics.Vector2.Distance(N(a2), N(b2)), Vector2.Distance(a2, b2));
            AssertClose(Numerics.Vector2.Lerp(N(a2), N(b2), t), Vector2.Lerp(a2, b2, t));
            AssertClose(Numerics.Vector2.Reflect(N(a2), N(n2)), Vector2.Reflect(a2, n2));
            AssertClose(Numerics.Vector2.Clamp(N(a2), -Numerics.Vector2.One * 0.5f, Numerics.Vector2.One * 0.5f), Vector2.Clamp(a2, -Vector2.One * 0.5f, Vector2.One * 0.5f));
            AssertClose(Numerics.Vector2.SquareRoot(Numerics.Vector2.Abs(N(a2))), Vector2.SquareRoot(Vector2.Abs(a2)));
            AssertClose(Numerics.Vector2.Transform(N(a2), N(input.Matrix3x2)), Vector2.Transform(a2, input.Matrix3x2));
            AssertClose(Numerics.Vector2.TransformNormal(N(a2), N(input.Matrix3x2)), Vector2.TransformNormal(a2, input.Matrix3x2));
            AssertClose(Numerics.Vector2.Transform(N(a2), N(input.Matrix4x4)), Vector2.Transform(a2, input.Matrix4x4));
            AssertClose((N(a2) * 2) - (N(b2) / 3) + (N(a2) * N(b2)), (a2 * 2) - (b2 / 3) + (a2 * b2));

            AssertClose(Numerics.Vector3.Dot(N(a3), N(b3)), Vector3.Dot(a3, b3));
            AssertClose(Numerics.Vector3.Cross(N(a3), N(b3)), Vector3.Cross(a3, b3));
            AssertClose(N(a3).Length(), a3.Length());
            AssertClose(Numerics.Vector3.Normalize(N(a3)), Vector3.Normalize(a3));
            AssertClose(Numerics.Vector3.Lerp(N(a3), N(b3), t), Vector3.Lerp(a3, b3, t));
            AssertClose(Numerics.Vector3.Reflect(N(a3), N(n3)), Vector3.Reflect(a3, n3));
            AssertClose(Numerics.Vector3.Min(N(a3), N(b3)) + Numerics.Vector3.Max(N(a3), N(b3)), Vector3.Min(a3, b3) + Vector3.Max(a3, b3));
            AssertClose(Numerics.Vector3.Transform(N(a3), N(input.Matrix4x4)), Vector3.Transform(a3, input.Matrix4x4));
            AssertClose(Numerics.Vector3.TransformNormal(N(a3), N(input.Matrix4x4)), Vector3.TransformNormal(a3, input.Matrix4x4));
            AssertClose(Numerics.Vector3.Transform(N(a3), N(input.Rotation)), Vector3.Transform(a3, input.Rotation));

            AssertClose(Numerics.Vector4.Dot(N(a4), N(b4)), Vector4.Dot(a4, b4));
            AssertClose(N(a4).Length(), a4.Length());
            AssertClose(Numerics.Vector4.Normalize(N(a4)), Vector4.Normalize(a4));
            AssertClose(Numerics.Vector4.Lerp(N(a4), N(b4), t), Vector4.Lerp(a4, b4, t));
            AssertClose(Numerics.Vector4.Transform(N(a4), N(input.Matrix4x4)), Vector4.Transform(a4, input.Matrix4x4));
            AssertClose(Numerics.Vector4.Transform(N(a3), N(input.Matrix4x4)), Vector4.Transform(a3, input.Matrix4x4));
            AssertClose(Numerics.Vector4.Transform(N(a2), N(input.Matrix4x4)), Vector4.Transform(a2, input.Matrix4x4));
            AssertClose(Numerics.Vector4.Transform(N(a4), N(input.Rotation)), Vector4.Transform(a4, input.Rotation));
        }
    }

    [Fact]
    public void WhenQuaternionsAreCalculated_ThenTheyAreWhatSystemNumericsGives()
    {
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var (q, r, t) = (input.Rotation, input.OtherRotation, input.Amount);
            var (axis, angle) = (Vector3.Normalize(input.A3), input.Angle);

            AssertClose(N(q) * N(r), q * r);
            AssertClose(Numerics.Quaternion.Concatenate(N(q), N(r)), Quaternion.Concatenate(q, r));
            AssertClose(Numerics.Quaternion.Conjugate(N(q)), Quaternion.Conjugate(q));
            AssertClose(Numerics.Quaternion.Inverse(N(q)), Quaternion.Inverse(q));
            AssertClose(Numerics.Quaternion.Normalize(N(q) * 3), Quaternion.Normalize(q * 3));
            AssertClose(Numerics.Quaternion.Dot(N(q), N(r)), Quaternion.Dot(q, r));
            AssertClose(Numerics.Quaternion.Lerp(N(q), N(r), t), Quaternion.Lerp(q, r, t));
            AssertClose(Numerics.Quaternion.Slerp(N(q), N(r), t), Quaternion.Slerp(q, r, t));
            AssertClose(Numerics.Quaternion.Slerp(N(q), N(q), t), Quaternion.Slerp(q, q, t));
            AssertClose(Numerics.Quaternion.CreateFromAxisAngle(N(axis), angle), Quaternion.CreateFromAxisAngle(axis, angle));
            AssertClose(Numerics.Quaternion.CreateFromYawPitchRoll(angle, input.A3.X * 4, input.A3.Y * 4), Quaternion.CreateFromYawPitchRoll(angle, input.A3.X * 4, input.A3.Y * 4));
            AssertClose(Numerics.Quaternion.CreateFromRotationMatrix(N(input.Rigid)), Quaternion.CreateFromRotationMatrix(input.Rigid));
        }
    }

    [Fact]
    public void WhenMatricesAreCalculated_ThenTheyAreWhatSystemNumericsGives()
    {
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var (m, n, m2, t) = (input.Matrix4x4, input.OtherMatrix4x4, input.Matrix3x2, input.Amount);
            var (axis, angle) = (Vector3.Normalize(input.A3), input.Angle);
            var (sin, cos) = ((float)Math.Sin(angle), (float)Math.Cos(angle));

            AssertClose(N(m) * N(n), m * n);
            AssertClose(N(m) + N(n) - (N(m) * 0.5f), m + n - (m * 0.5f));
            AssertClose(-N(m), -m);
            AssertClose(Numerics.Matrix4x4.Transpose(N(m)), Matrix4x4.Transpose(m));
            AssertClose(Numerics.Matrix4x4.Lerp(N(m), N(n), t), Matrix4x4.Lerp(m, n, t));
            AssertClose(Numerics.Matrix4x4.CreateTranslation(N(input.A3)), Matrix4x4.CreateTranslation(input.A3));
            AssertClose(Numerics.Matrix4x4.CreateScale(N(input.A3)), Matrix4x4.CreateScale(input.A3));
            AssertClose(Numerics.Matrix4x4.CreateRotationX(angle), Matrix4x4.CreateRotationX(angle));
            AssertClose(Numerics.Matrix4x4.CreateRotationY(angle), Matrix4x4.CreateRotationY(angle));
            AssertClose(Numerics.Matrix4x4.CreateRotationZ(angle), Matrix4x4.CreateRotationZ(angle));
            AssertClose(Numerics.Matrix4x4.CreateFromAxisAngle(N(axis), angle), Matrix4x4.CreateFromAxisAngle(axis, angle));
            AssertClose(Numerics.Matrix4x4.CreateFromQuaternion(N(input.Rotation)), Matrix4x4.CreateFromQuaternion(input.Rotation));
            AssertClose(Numerics.Matrix4x4.CreateFromYawPitchRoll(angle, input.A3.X, input.A3.Y), Matrix4x4.CreateFromYawPitchRoll(angle, input.A3.X, input.A3.Y));
            AssertClose(Numerics.Matrix4x4.CreatePerspectiveFieldOfView(0.5f + t, 1 + t, 0.1f, 100), Matrix4x4.CreatePerspectiveFieldOfView(0.5f + t, 1 + t, 0.1f, 100));
            AssertClose(Numerics.Matrix4x4.CreateOrthographic(1 + t, 2 + t, 0.1f, 10), Matrix4x4.CreateOrthographic(1 + t, 2 + t, 0.1f, 10));
            AssertClose(Numerics.Matrix4x4.CreateOrthographicOffCenter(-1, 1 + t, -2, 2 + t, 0.1f, 10), Matrix4x4.CreateOrthographicOffCenter(-1, 1 + t, -2, 2 + t, 0.1f, 10));
            AssertClose(Numerics.Matrix4x4.CreateLookAt(N(input.A3), N(input.B3), Numerics.Vector3.UnitY), Matrix4x4.CreateLookAt(input.A3, input.B3, Vector3.UnitY));
            AssertClose(N(input.Rigid).GetDeterminant(), input.Rigid.Determinant);
            Assert.True(Numerics.Matrix4x4.Invert(N(input.Rigid), out var expectedInverse));
            Assert.True(Matrix4x4.Invert(input.Rigid, out var inverse));
            AssertClose(expectedInverse, inverse);

            AssertClose(N(m2) * N(input.OtherMatrix3x2), m2 * input.OtherMatrix3x2);
            AssertClose(N(m2) + N(input.OtherMatrix3x2) - (N(m2) * 0.5f), m2 + input.OtherMatrix3x2 - (m2 * 0.5f));
            AssertClose(Numerics.Matrix3x2.CreateTranslation(N(input.A2)), Matrix3x2.CreateTranslation(input.A2));
            AssertClose(Numerics.Matrix3x2.CreateScale(N(input.A2)), Matrix3x2.CreateScale(input.A2));
            AssertClose(new Numerics.Matrix3x2(cos, sin, -sin, cos, 0, 0), Matrix3x2.CreateRotation(angle));
            AssertClose(N(input.Rigid2).GetDeterminant(), input.Rigid2.Determinant);
            Assert.True(Numerics.Matrix3x2.Invert(N(input.Rigid2), out var expectedInverse2));
            Assert.True(Matrix3x2.Invert(input.Rigid2, out var inverse2));
            AssertClose(expectedInverse2, inverse2);
        }
    }

    [Fact]
    public void WhenTheLayoutOfTheTypesIsRead_ThenItIsThatOfSystemNumerics()
    {
        Assert.Equal(Marshal.SizeOf<Numerics.Vector2>(), Marshal.SizeOf<Vector2>());
        Assert.Equal(Marshal.SizeOf<Numerics.Vector3>(), Marshal.SizeOf<Vector3>());
        Assert.Equal(Marshal.SizeOf<Numerics.Vector4>(), Marshal.SizeOf<Vector4>());
        Assert.Equal(Marshal.SizeOf<Numerics.Quaternion>(), Marshal.SizeOf<Quaternion>());
        Assert.Equal(Marshal.SizeOf<Numerics.Matrix3x2>(), Marshal.SizeOf<Matrix3x2>());
        Assert.Equal(Marshal.SizeOf<Numerics.Matrix4x4>(), Marshal.SizeOf<Matrix4x4>());
        Assert.Equal(Marshal.OffsetOf<Numerics.Matrix4x4>(nameof(Matrix4x4.M43)), Marshal.OffsetOf<Matrix4x4>(nameof(Matrix4x4.M43)));
    }

    private static Numerics.Vector2 N(Vector2 value)
    {
        return Unsafe.BitCast<Vector2, Numerics.Vector2>(value);
    }

    private static Numerics.Vector3 N(Vector3 value)
    {
        return Unsafe.BitCast<Vector3, Numerics.Vector3>(value);
    }

    private static Numerics.Vector4 N(Vector4 value)
    {
        return Unsafe.BitCast<Vector4, Numerics.Vector4>(value);
    }

    private static Numerics.Quaternion N(Quaternion value)
    {
        return Unsafe.BitCast<Quaternion, Numerics.Quaternion>(value);
    }

    private static Numerics.Matrix3x2 N(Matrix3x2 value)
    {
        return Unsafe.BitCast<Matrix3x2, Numerics.Matrix3x2>(value);
    }

    private static Numerics.Matrix4x4 N(Matrix4x4 value)
    {
        return Unsafe.BitCast<Matrix4x4, Numerics.Matrix4x4>(value);
    }

    private static void AssertClose<TExpected, TActual>(
        TExpected expected,
        TActual actual)
        where TExpected : unmanaged
        where TActual : unmanaged
    {
        var expectedValues = MemoryMarshal.Cast<TExpected, float>(new ReadOnlySpan<TExpected>(in expected));
        var actualValues = MemoryMarshal.Cast<TActual, float>(new ReadOnlySpan<TActual>(in actual));
        Assert.Equal(expectedValues.Length, actualValues.Length);
        for (var i = 0; i < expectedValues.Length; i++)
        {
            var difference = MathF.Abs(expectedValues[i] - actualValues[i]);
            var isClose = difference <= Tolerance * MathF.Max(1, MathF.Abs(expectedValues[i])) || (float.IsNaN(expectedValues[i]) && float.IsNaN(actualValues[i]));
            if (!isClose)
            {
                Assert.Fail($"{typeof(TActual).Name} element {i} is {actualValues[i]:R}, not {expectedValues[i]:R}");
            }
        }
    }
}
