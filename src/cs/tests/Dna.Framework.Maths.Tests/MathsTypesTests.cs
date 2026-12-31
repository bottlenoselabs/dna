// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class MathsTypesTests
{
    private const ulong ExpectedHash = 15590755953197948460;
    private const ulong ExpectedHashOfTheRest = 4057789601590180793;
    private const ulong ExpectedHashOfRays = 5694935095202708757;

    [Fact]
    public void GivenAMatrix4x4ThatCannotBeInverted_WhenItIsInverted_ThenItGivesNaN()
    {
        Assert.False(Matrix4x4.Invert(Matrix4x4.CreateScale(0), out var inverse));
        Assert.True(float.IsNaN(inverse.M11) && float.IsNaN(inverse.M44));
    }

    [Fact]
    public void GivenAMatrix3x2ThatCannotBeInverted_WhenItIsInverted_ThenItGivesNaN()
    {
        Assert.False(Matrix3x2.Invert(Matrix3x2.CreateScale(0), out var inverse2));
        Assert.True(float.IsNaN(inverse2.M11) && float.IsNaN(inverse2.M32));
    }

    [Fact]
    public void WhenOneComponentOfAValueChanges_ThenItIsNotEqualToTheOldValue()
    {
        AssertEachComponentIsCompared<Vector2>(2, static (left, right) => left == right);
        AssertEachComponentIsCompared<Vector3>(3, static (left, right) => left == right);
        AssertEachComponentIsCompared<Vector4>(4, static (left, right) => left == right);
        AssertEachComponentIsCompared<Quaternion>(4, static (left, right) => left == right);
        AssertEachComponentIsCompared<Matrix3x2>(6, static (left, right) => left == right);
        AssertEachComponentIsCompared<Matrix4x4>(16, static (left, right) => left == right);
    }

    [Fact]
    public void WhenValuesAreCompared_ThenTheOperatorsSayWhetherTheyAreEqual()
    {
        Assert.True(new Vector3(1, 2, 3) == new Vector3(1, 2, 3));
        Assert.True(new Vector3(1, 2, 3) != new Vector3(1, 2, 4));
        Assert.True(Matrix4x4.Identity == Matrix4x4.CreateScale(1));
        Assert.True(Matrix4x4.Identity != Matrix4x4.CreateTranslation(0, 0, 1));
        Assert.True(Quaternion.Identity == new Quaternion(0, 0, 0, 1));
    }

    [Fact]
    public void WhenTypesAreCalculated_ThenTheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var (a3, b3, a4, q, r, m, n, t) = (input.A3, input.B3, input.A4, input.Rotation, input.OtherRotation, input.Matrix4x4, input.OtherMatrix4x4, input.Amount);
            hash = AddToHash(hash, Vector2.Normalize(input.A2) + Vector2.Lerp(input.A2, input.B2, t) + Vector2.Transform(input.A2, input.Matrix3x2));
            hash = AddToHash(hash, Vector3.Normalize(a3) + Vector3.Cross(a3, b3) + Vector3.Lerp(a3, b3, t) + Vector3.Reflect(a3, Vector3.Normalize(b3)));
            hash = AddToHash(hash, Vector3.Transform(a3, m) + Vector3.Transform(a3, q) + Vector3.TransformNormal(a3, m));
            hash = AddToHash(hash, Vector4.Transform(a4, m) + Vector4.Normalize(a4) + Vector4.Lerp(a4, input.B4, t));
            hash = AddToHash(hash, (q * r) + Quaternion.Inverse(q) + Quaternion.Lerp(q, r, t) + Quaternion.Slerp(q, r, t));
            hash = AddToHash(hash, Quaternion.CreateFromAxisAngle(Vector3.Normalize(a3), input.Angle) + Quaternion.CreateFromYawPitchRoll(input.Angle, a3.X, a3.Y) + Quaternion.CreateFromRotationMatrix(input.Rigid));
            hash = AddToHash(hash, (m * n) + Matrix4x4.Lerp(m, n, t) + Matrix4x4.CreateFromQuaternion(q) + Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(a3), input.Angle));
            hash = AddToHash(hash, Matrix4x4.CreateLookAt(a3, b3, Vector3.UnitY) + Matrix4x4.CreatePerspectiveFieldOfView(0.5f + t, 1 + t, 0.1f, 100) + Matrix4x4.CreateRotationY(input.Angle));
            _ = Matrix4x4.Invert(input.Rigid, out var inverse);
            hash = AddToHash(hash, inverse);
            hash = AddToHash(hash, new Vector2(input.Rigid.Determinant, input.Rigid2.Determinant));
            _ = Matrix3x2.Invert(input.Rigid2, out var inverse2);
            hash = AddToHash(hash, (input.Matrix3x2 * input.OtherMatrix3x2) + inverse2 + Matrix3x2.CreateRotation(input.Angle));
        }

        Assert.Equal(ExpectedHash, hash);
    }

    [Fact]
    public void WhenTheRestOfTheTypesIsCalculated_ThenTheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var (a2, b2, a3, b3, a4, b4) = (input.A2, input.B2, input.A3, input.B3, input.A4, input.B4);
            hash = AddToHash(hash, new Vector4(Vector2.Dot(a2, b2), a2.Length(), Vector2.Distance(a2, b2), Vector3.Dot(a3, b3)));
            hash = AddToHash(hash, new Vector4(a3.Length(), Vector4.Dot(a4, b4), a4.Length(), Quaternion.Dot(input.Rotation, input.OtherRotation)));
            hash = AddToHash(hash, Vector2.Reflect(a2, Vector2.Normalize(b2)));
            hash = AddToHash(hash, Vector2.Clamp(a2, -Vector2.One * 0.5f, Vector2.One * 0.5f));
            hash = AddToHash(hash, Vector2.SquareRoot(Vector2.Abs(a2)));
            hash = AddToHash(hash, Vector2.TransformNormal(a2, input.Matrix3x2));
            hash = AddToHash(hash, Vector2.Transform(a2, input.Matrix4x4));
            hash = AddToHash(hash, (a2 * 2) - (b2 / 3) + (a2 * b2));
            hash = AddToHash(hash, Vector3.Min(a3, b3));
            hash = AddToHash(hash, Vector3.Max(a3, b3));
            hash = AddToHash(hash, Vector4.Transform(a3, input.Matrix4x4));
            hash = AddToHash(hash, Vector4.Transform(a2, input.Matrix4x4));
            hash = AddToHash(hash, Vector4.Transform(a4, input.Rotation));

            hash = AddToHash(hash, Quaternion.Concatenate(input.Rotation, input.OtherRotation));
            hash = AddToHash(hash, Quaternion.Conjugate(input.Rotation));
            hash = AddToHash(hash, Quaternion.Normalize(input.Rotation * 3));
            hash = AddToHash(hash, Quaternion.Slerp(input.Rotation, input.Rotation, input.Amount));

            hash = AddToHash(hash, input.Matrix4x4 - (input.OtherMatrix4x4 * 0.5f));
            hash = AddToHash(hash, -input.Matrix4x4);
            hash = AddToHash(hash, Matrix4x4.Transpose(input.Matrix4x4));
            hash = AddToHash(hash, Matrix4x4.CreateRotationX(input.Angle));
            hash = AddToHash(hash, Matrix4x4.CreateRotationZ(input.Angle));
            hash = AddToHash(hash, Matrix4x4.CreateFromYawPitchRoll(input.Angle, a3.X, a3.Y));
            hash = AddToHash(hash, Matrix4x4.CreateOrthographic(1 + input.Amount, 2 + input.Amount, 0.1f, 10));
            hash = AddToHash(hash, Matrix4x4.CreateOrthographicOffCenter(-1, 1 + input.Amount, -2, 2 + input.Amount, 0.1f, 10));
            hash = AddToHash(hash, input.Matrix3x2 - (input.OtherMatrix3x2 * 0.5f));
        }

        Assert.Equal(ExpectedHashOfTheRest, hash);
    }

    [Fact]
    public void WhenRaysAreTriedOnSpheres_ThenTheResultsAreTheSameOnEveryPlatform()
    {
        var hash = 14695981039346656037UL;
        var hitCount = 0;
        foreach (var input in MathsTypesSamples.Inputs())
        {
            var worldToCamera = Matrix4x4.CreateFromQuaternion(input.Rotation) * Matrix4x4.CreateTranslation(input.A3.X, input.A3.Y, input.A3.Z - 3);
            var worldToImage = worldToCamera * Matrix4x4.CreatePerspectiveFieldOfView(0.5f + input.Amount, 1.5f, 2000, 0.05f);
            var ray = Ray.CreateFromImage(Vector2.Abs(input.A2), worldToImage);
            hitCount += ray.TryHit(new Sphere(input.B3, 1 + input.Amount), out var distance) ? 1 : 0;
            hash = AddToHash(hash, ray.Origin);
            hash = AddToHash(hash, ray.GetPoint(distance));
        }

        Assert.InRange(hitCount, 1000, 4000);
        Assert.Equal(ExpectedHashOfRays, hash);
    }

    private static void AssertEachComponentIsCompared<T>(int componentCount, Func<T, T, bool> areEqual)
        where T : unmanaged
    {
        for (var i = 0; i < componentCount; i++)
        {
            var old = default(T);
            var components = MemoryMarshal.Cast<T, float>(new Span<T>(ref old));
            for (var j = 0; j < componentCount; j++)
            {
                components[j] = j + 1;
            }

            var changed = old;
            Assert.True(areEqual(changed, old));

            MemoryMarshal.Cast<T, float>(new Span<T>(ref changed))[i] = -1;

            Assert.False(areEqual(changed, old));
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
