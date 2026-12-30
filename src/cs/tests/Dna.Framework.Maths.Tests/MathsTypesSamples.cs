// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class MathsTypesSamples
{
    private const int SampleCount = 5_000;

    public static IEnumerable<MathsTypesInput> Inputs()
    {
        var state = 13579UL;
        for (var i = 0; i < SampleCount; i++)
        {
            var input = default(MathsTypesInput);
            input.A2 = new Vector2(Next(ref state), Next(ref state));
            input.B2 = new Vector2(Next(ref state), Next(ref state));
            input.A3 = new Vector3(Next(ref state), Next(ref state), Next(ref state));
            input.B3 = new Vector3(Next(ref state), Next(ref state), Next(ref state));
            input.A4 = new Vector4(Next(ref state), Next(ref state), Next(ref state), Next(ref state));
            input.B4 = new Vector4(Next(ref state), Next(ref state), Next(ref state), Next(ref state));
            input.Amount = (Next(ref state) + 1) / 2;
            input.Angle = Next(ref state) * 10;
            input.Rotation = NextRotation(ref state);
            input.OtherRotation = NextRotation(ref state);
            input.Matrix4x4 = NextMatrix4x4(ref state);
            input.OtherMatrix4x4 = NextMatrix4x4(ref state);
            input.Matrix3x2 = new Matrix3x2(Next(ref state), Next(ref state), Next(ref state), Next(ref state), Next(ref state), Next(ref state));
            input.OtherMatrix3x2 = new Matrix3x2(Next(ref state), Next(ref state), Next(ref state), Next(ref state), Next(ref state), Next(ref state));
            var scale = new Vector3(1.5f + Next(ref state), 1.5f + Next(ref state), 1.5f + Next(ref state));
            input.Rigid = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(input.Rotation) * Matrix4x4.CreateTranslation(input.B3);
            input.Rigid2 = Matrix3x2.CreateScale(scale.X, scale.Y) * Matrix3x2.CreateRotation(input.Angle) * Matrix3x2.CreateTranslation(input.B2);
            yield return input;
        }
    }

    private static float Next(ref ulong state)
    {
        state = (state * 6364136223846793005UL) + 1442695040888963407UL;
        return ((state >> 40) / (float)(1 << 24) * 2) - 1;
    }

    private static Quaternion NextRotation(ref ulong state)
    {
        var (x, y, z, w) = (Next(ref state), Next(ref state), Next(ref state), Next(ref state) + 0.01f);
        var length = (float)Math.Sqrt(((double)x * x) + ((double)y * y) + ((double)z * z) + ((double)w * w));
        return new Quaternion(x / length, y / length, z / length, w / length);
    }

    private static Matrix4x4 NextMatrix4x4(ref ulong state)
    {
        return new Matrix4x4(
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state),
            Next(ref state));
    }
}
