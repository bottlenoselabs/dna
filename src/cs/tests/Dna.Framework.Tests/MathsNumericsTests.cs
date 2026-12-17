// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MathsNumericsTests
{
    private const int SampleCount = 20_000;
    private const float Tolerance = 4e-6f;
    private const ulong ExpectedHash = 10172616368382438401;

    [Fact]
    public void RotationsAreThoseOfSystemNumerics()
    {
        foreach (var (angle, axis, _) in Inputs())
        {
            var (sin, cos) = ((float)Math.Sin(angle), (float)Math.Cos(angle));
            AssertClose(new Matrix3x2(cos, sin, -sin, cos, 0, 0), Maths.Matrix3x2Rotation(angle), angle);
            AssertClose(Matrix4x4.CreateRotationX(angle), Maths.Matrix4x4RotationX(angle), angle);
            AssertClose(Matrix4x4.CreateRotationY(angle), Maths.Matrix4x4RotationY(angle), angle);
            AssertClose(Matrix4x4.CreateRotationZ(angle), Maths.Matrix4x4RotationZ(angle), angle);
            AssertClose(Matrix4x4.CreateFromAxisAngle(axis, angle), Maths.Matrix4x4FromAxisAngle(axis, angle), angle);
            AssertClose(Quaternion.CreateFromAxisAngle(axis, angle), Maths.QuaternionFromAxisAngle(axis, angle), angle);
        }
    }

    [Fact]
    public void YawPitchRollIsThatOfSystemNumerics()
    {
        foreach (var (angle, axis, _) in Inputs())
        {
            var (yaw, pitch, roll) = (angle, axis.X * 4, axis.Y * 4);

            AssertClose(Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll), Maths.QuaternionFromYawPitchRoll(yaw, pitch, roll), angle);
            AssertClose(Matrix4x4.CreateFromYawPitchRoll(yaw, pitch, roll), Maths.Matrix4x4FromYawPitchRoll(yaw, pitch, roll), angle);
        }
    }

    [Fact]
    public void SlerpIsThatOfSystemNumerics()
    {
        foreach (var (angle, axis, amount) in Inputs())
        {
            var from = Quaternion.CreateFromAxisAngle(axis, angle);
            var to = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(axis.Z, axis.X, axis.Y + 1)), angle * amount);

            AssertClose(Quaternion.Slerp(from, to, amount), Maths.QuaternionSlerp(from, to, amount), amount);
            AssertClose(Quaternion.Slerp(from, from, amount), Maths.QuaternionSlerp(from, from, amount), amount);
        }
    }

    [Fact]
    public void PerspectiveIsThatOfSystemNumerics()
    {
        foreach (var (angle, axis, amount) in Inputs())
        {
            var fieldOfView = float.Clamp(MathF.Abs(angle) % MathF.PI, 0.01f, 3.1f);
            var aspectRatio = 0.25f + (amount * 4);
            var near = 0.01f + MathF.Abs(axis.X);
            var far = near + 1 + (MathF.Abs(axis.Y) * 1000);

            AssertClose(Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView, aspectRatio, near, far), Maths.Matrix4x4PerspectiveFieldOfView(fieldOfView, aspectRatio, near, far), fieldOfView);
            AssertClose(Matrix4x4.CreatePerspectiveFieldOfView(fieldOfView, aspectRatio, near, float.PositiveInfinity), Maths.Matrix4x4PerspectiveFieldOfView(fieldOfView, aspectRatio, near, float.PositiveInfinity), fieldOfView);
        }
    }

    [Fact]
    public void TheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        foreach (var (angle, axis, amount) in Inputs())
        {
            var rotation = Maths.QuaternionFromAxisAngle(axis, angle);
            hash = AddToHash(hash, Maths.Matrix3x2Rotation(angle));
            hash = AddToHash(hash, Maths.Matrix4x4RotationX(angle));
            hash = AddToHash(hash, Maths.Matrix4x4RotationY(angle));
            hash = AddToHash(hash, Maths.Matrix4x4RotationZ(angle));
            hash = AddToHash(hash, Maths.Matrix4x4FromAxisAngle(axis, angle));
            hash = AddToHash(hash, Maths.Matrix4x4FromYawPitchRoll(angle, axis.X, axis.Y));
            hash = AddToHash(hash, Maths.Matrix4x4PerspectiveFieldOfView(0.5f + amount, 1 + amount, 0.1f, 100 + angle));
            hash = AddToHash(hash, rotation);
            hash = AddToHash(hash, Maths.QuaternionFromYawPitchRoll(angle, axis.X, axis.Y));
            hash = AddToHash(hash, Maths.QuaternionSlerp(rotation, Maths.QuaternionFromAxisAngle(Vector3.UnitY, amount), amount));
        }

        Assert.Equal(ExpectedHash, hash);
    }

    private static IEnumerable<(float Angle, Vector3 Axis, float Amount)> Inputs()
    {
        foreach (var angle in new[] { 0f, MathF.PI / 2, MathF.PI, -MathF.PI / 2, 2 * MathF.PI, 1e-7f, 1000f })
        {
            yield return (angle, Vector3.UnitX, 0.5f);
            yield return (angle, Vector3.UnitY, 0);
            yield return (angle, Vector3.UnitZ, 1);
        }

        var state = 24680UL;
        for (var i = 0; i < SampleCount; i++)
        {
            state = NextState(state);
            var angle = (((state >> 40) / (float)(1 << 24)) - 0.5f) * 40;
            state = NextState(state);
            var x = ((state >> 40) / (float)(1 << 24)) - 0.5f;
            state = NextState(state);
            var y = ((state >> 40) / (float)(1 << 24)) - 0.5f;
            state = NextState(state);
            var z = ((state >> 40) / (float)(1 << 24)) - 0.5f;
            state = NextState(state);
            var amount = (state >> 40) / (float)(1 << 24);
            yield return (angle, Vector3.Normalize(new Vector3(x, y, z + 0.01f)), amount);
        }
    }

    private static ulong NextState(ulong state)
    {
        return (state * 6364136223846793005UL) + 1442695040888963407UL;
    }

    private static void AssertClose<T>(
        T expected,
        T actual,
        float input)
        where T : unmanaged
    {
        var expectedValues = MemoryMarshal.Cast<T, float>(new ReadOnlySpan<T>(in expected));
        var actualValues = MemoryMarshal.Cast<T, float>(new ReadOnlySpan<T>(in actual));
        for (var i = 0; i < expectedValues.Length; i++)
        {
            var difference = MathF.Abs(expectedValues[i] - actualValues[i]);
            Assert.True(difference <= Tolerance * MathF.Max(1, MathF.Abs(expectedValues[i])), $"{typeof(T).Name} for {input:R}: {actual}, not {expected}");
        }
    }

    private static ulong AddToHash<T>(
        ulong hash,
        T value)
        where T : unmanaged
    {
        foreach (var item in MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)))
        {
            hash = (hash ^ item) * 1099511628211UL;
        }

        return hash;
    }
}
