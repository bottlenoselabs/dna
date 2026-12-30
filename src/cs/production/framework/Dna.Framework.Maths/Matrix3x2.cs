// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct Matrix3x2
{
    public float M11;
    public float M12;
    public float M21;
    public float M22;
    public float M31;
    public float M32;

    public Matrix3x2(
        float m11,
        float m12,
        float m21,
        float m22,
        float m31,
        float m32)
    {
        M11 = m11;
        M12 = m12;
        M21 = m21;
        M22 = m22;
        M31 = m31;
        M32 = m32;
    }

    public static Matrix3x2 Identity => new(
        1,
        0,
        0,
        1,
        0,
        0);

    public Vector2 Translation
    {
        readonly get => new(M31, M32);
        set => (M31, M32) = (value.X, value.Y);
    }

    public static Matrix3x2 operator *(in Matrix3x2 left, in Matrix3x2 right)
    {
        return new Matrix3x2(
            (left.M11 * right.M11) + (left.M12 * right.M21),
            (left.M11 * right.M12) + (left.M12 * right.M22),
            (left.M21 * right.M11) + (left.M22 * right.M21),
            (left.M21 * right.M12) + (left.M22 * right.M22),
            (left.M31 * right.M11) + (left.M32 * right.M21) + right.M31,
            (left.M31 * right.M12) + (left.M32 * right.M22) + right.M32);
    }

    public static Matrix3x2 operator *(in Matrix3x2 left, float right)
    {
        return new Matrix3x2(
            left.M11 * right,
            left.M12 * right,
            left.M21 * right,
            left.M22 * right,
            left.M31 * right,
            left.M32 * right);
    }

    public static Matrix3x2 operator +(in Matrix3x2 left, in Matrix3x2 right)
    {
        return new Matrix3x2(
            left.M11 + right.M11,
            left.M12 + right.M12,
            left.M21 + right.M21,
            left.M22 + right.M22,
            left.M31 + right.M31,
            left.M32 + right.M32);
    }

    public static Matrix3x2 operator -(in Matrix3x2 left, in Matrix3x2 right)
    {
        return new Matrix3x2(
            left.M11 - right.M11,
            left.M12 - right.M12,
            left.M21 - right.M21,
            left.M22 - right.M22,
            left.M31 - right.M31,
            left.M32 - right.M32);
    }

    public static bool operator ==(in Matrix3x2 left, in Matrix3x2 right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(in Matrix3x2 left, in Matrix3x2 right)
    {
        return !left.Equals(right);
    }

    public static Matrix3x2 Add(in Matrix3x2 left, in Matrix3x2 right)
    {
        return left + right;
    }

    public static Matrix3x2 Subtract(in Matrix3x2 left, in Matrix3x2 right)
    {
        return left - right;
    }

    public static Matrix3x2 Multiply(in Matrix3x2 left, in Matrix3x2 right)
    {
        return left * right;
    }

    public static Matrix3x2 Multiply(in Matrix3x2 left, float right)
    {
        return left * right;
    }

    public static Matrix3x2 CreateTranslation(Vector2 position)
    {
        return CreateTranslation(position.X, position.Y);
    }

    public static Matrix3x2 CreateTranslation(float x, float y)
    {
        return new Matrix3x2(
            1,
            0,
            0,
            1,
            x,
            y);
    }

    public static Matrix3x2 CreateScale(float scale)
    {
        return CreateScale(scale, scale);
    }

    public static Matrix3x2 CreateScale(Vector2 scales)
    {
        return CreateScale(scales.X, scales.Y);
    }

    public static Matrix3x2 CreateScale(float x, float y)
    {
        return new Matrix3x2(
            x,
            0,
            0,
            y,
            0,
            0);
    }

    public static Matrix3x2 CreateRotation(float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Matrix3x2(
            cos,
            sin,
            -sin,
            cos,
            0,
            0);
    }

    public static bool Invert(in Matrix3x2 matrix, out Matrix3x2 result)
    {
        var determinant = matrix.Determinant;
        if (MathF.Abs(determinant) < float.Epsilon)
        {
            result = new Matrix3x2(
                float.NaN,
                float.NaN,
                float.NaN,
                float.NaN,
                float.NaN,
                float.NaN);
            return false;
        }

        var inverse = 1 / determinant;
        result = new Matrix3x2(
            matrix.M22 * inverse,
            -matrix.M12 * inverse,
            -matrix.M21 * inverse,
            matrix.M11 * inverse,
            ((matrix.M21 * matrix.M32) - (matrix.M31 * matrix.M22)) * inverse,
            ((matrix.M31 * matrix.M12) - (matrix.M11 * matrix.M32)) * inverse);
        return true;
    }

    public readonly float Determinant => (M11 * M22) - (M21 * M12);

    public readonly bool Equals(in Matrix3x2 other)
    {
        return M11 == other.M11 && M12 == other.M12 && M21 == other.M21 && M22 == other.M22 && M31 == other.M31 && M32 == other.M32;
    }
}
