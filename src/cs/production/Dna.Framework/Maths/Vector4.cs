// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct Vector4 : IEquatable<Vector4>
{
    public float X;
    public float Y;
    public float Z;
    public float W;

    public Vector4(float value)
    {
        X = value;
        Y = value;
        Z = value;
        W = value;
    }

    public Vector4(
        Vector2 value,
        float z,
        float w)
    {
        X = value.X;
        Y = value.Y;
        Z = z;
        W = w;
    }

    public Vector4(Vector3 value, float w)
    {
        X = value.X;
        Y = value.Y;
        Z = value.Z;
        W = w;
    }

    public Vector4(
        float x,
        float y,
        float z,
        float w)
    {
        X = x;
        Y = y;
        Z = z;
        W = w;
    }

    public static Vector4 Zero => default;

    public static Vector4 One => new(1);

    public static Vector4 UnitX => new(1, 0, 0, 0);

    public static Vector4 UnitY => new(0, 1, 0, 0);

    public static Vector4 UnitZ => new(0, 0, 1, 0);

    public static Vector4 UnitW => new(0, 0, 0, 1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator +(Vector4 left, Vector4 right)
    {
        return new Vector4(left.X + right.X, left.Y + right.Y, left.Z + right.Z, left.W + right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator -(Vector4 left, Vector4 right)
    {
        return new Vector4(left.X - right.X, left.Y - right.Y, left.Z - right.Z, left.W - right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator -(Vector4 value)
    {
        return new Vector4(-value.X, -value.Y, -value.Z, -value.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator *(Vector4 left, Vector4 right)
    {
        return new Vector4(left.X * right.X, left.Y * right.Y, left.Z * right.Z, left.W * right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator *(Vector4 left, float right)
    {
        return new Vector4(left.X * right, left.Y * right, left.Z * right, left.W * right);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator *(float left, Vector4 right)
    {
        return new Vector4(left * right.X, left * right.Y, left * right.Z, left * right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator /(Vector4 left, Vector4 right)
    {
        return new Vector4(left.X / right.X, left.Y / right.Y, left.Z / right.Z, left.W / right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 operator /(Vector4 left, float right)
    {
        return new Vector4(left.X / right, left.Y / right, left.Z / right, left.W / right);
    }

    public static bool operator ==(Vector4 left, Vector4 right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Vector4 left, Vector4 right)
    {
        return !left.Equals(right);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Add(Vector4 left, Vector4 right)
    {
        return left + right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Subtract(Vector4 left, Vector4 right)
    {
        return left - right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Negate(Vector4 value)
    {
        return -value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Multiply(Vector4 left, Vector4 right)
    {
        return left * right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Multiply(Vector4 left, float right)
    {
        return left * right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Multiply(float left, Vector4 right)
    {
        return left * right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Divide(Vector4 left, Vector4 right)
    {
        return left / right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Divide(Vector4 left, float right)
    {
        return left / right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Dot(Vector4 left, Vector4 right)
    {
        return (left.X * right.X) + (left.Y * right.Y) + (left.Z * right.Z) + (left.W * right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Normalize(Vector4 value)
    {
        return value / value.Length();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Distance(Vector4 left, Vector4 right)
    {
        return (left - right).Length();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float DistanceSquared(Vector4 left, Vector4 right)
    {
        return (left - right).LengthSquared();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Lerp(
        Vector4 from,
        Vector4 to,
        float amount)
    {
        return (from * (1 - amount)) + (to * amount);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Min(Vector4 left, Vector4 right)
    {
        return new Vector4(Maths.Min(left.X, right.X), Maths.Min(left.Y, right.Y), Maths.Min(left.Z, right.Z), Maths.Min(left.W, right.W));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Max(Vector4 left, Vector4 right)
    {
        return new Vector4(Maths.Max(left.X, right.X), Maths.Max(left.Y, right.Y), Maths.Max(left.Z, right.Z), Maths.Max(left.W, right.W));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Clamp(
        Vector4 value,
        Vector4 min,
        Vector4 max)
    {
        return Min(Max(value, min), max);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Abs(Vector4 value)
    {
        return new Vector4(MathF.Abs(value.X), MathF.Abs(value.Y), MathF.Abs(value.Z), MathF.Abs(value.W));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 SquareRoot(Vector4 value)
    {
        return new Vector4(MathF.Sqrt(value.X), MathF.Sqrt(value.Y), MathF.Sqrt(value.Z), MathF.Sqrt(value.W));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Transform(Vector4 vector, in Matrix4x4 matrix)
    {
        return FromVector128(Matrix4x4.Combine(
            vector.X,
            vector.Y,
            vector.Z,
            vector.W,
            matrix));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Transform(Vector3 position, in Matrix4x4 matrix)
    {
        return Transform(new Vector4(position, 1), matrix);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Transform(Vector2 position, in Matrix4x4 matrix)
    {
        return Transform(new Vector4(position, 0, 1), matrix);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector4 Transform(Vector4 value, Quaternion rotation)
    {
        return new Vector4(Vector3.Transform(new Vector3(value.X, value.Y, value.Z), rotation), value.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly float Length()
    {
        return MathF.Sqrt(LengthSquared());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly float LengthSquared()
    {
        return Dot(this, this);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly Vector3 AsVector3()
    {
        return new Vector3(X, Y, Z);
    }

    public readonly bool Equals(Vector4 other)
    {
        return X == other.X && Y == other.Y && Z == other.Z && W == other.W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector4 FromVector128(Vector128<float> value)
    {
        var result = default(Vector4);
        unsafe
        {
            value.StoreUnsafe(ref result.X);
        }

        return result;
    }
}
