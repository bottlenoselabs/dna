// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct Quaternion : IEquatable<Quaternion>
{
    private const float SlerpEpsilon = 1e-6f;

    public float X;
    public float Y;
    public float Z;
    public float W;

    public Vector3 Vector => new(X, Y, Z);

    public Quaternion(Vector3 vector, float w)
    {
        X = vector.X;
        Y = vector.Y;
        Z = vector.Z;
        W = w;
    }

    public Quaternion(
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

    public static Quaternion Identity => new(0, 0, 0, 1);

    public static Quaternion Zero => default;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator +(Quaternion left, Quaternion right)
    {
        return FromVector128(ToVector128(left) + ToVector128(right));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator -(Quaternion left, Quaternion right)
    {
        return FromVector128(ToVector128(left) - ToVector128(right));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator -(Quaternion value)
    {
        return FromVector128(-ToVector128(value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator *(Quaternion left, Quaternion right)
    {
        var cross = Vector3.Cross(left.Vector, right.Vector);
        return new Quaternion(
            (left.X * right.W) + (right.X * left.W) + cross.X,
            (left.Y * right.W) + (right.Y * left.W) + cross.Y,
            (left.Z * right.W) + (right.Z * left.W) + cross.Z,
            (left.W * right.W) - Vector3.Dot(left.Vector, right.Vector));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator *(Quaternion left, float right)
    {
        return FromVector128(ToVector128(left) * right);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion operator /(Quaternion left, float right)
    {
        return FromVector128(ToVector128(left) / right);
    }

    public static bool operator ==(Quaternion left, Quaternion right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Quaternion left, Quaternion right)
    {
        return !left.Equals(right);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Add(Quaternion left, Quaternion right)
    {
        return left + right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Subtract(Quaternion left, Quaternion right)
    {
        return left - right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Negate(Quaternion value)
    {
        return -value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Multiply(Quaternion left, Quaternion right)
    {
        return left * right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Multiply(Quaternion left, float right)
    {
        return left * right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Divide(Quaternion left, float right)
    {
        return left / right;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Concatenate(Quaternion first, Quaternion second)
    {
        return second * first;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Dot(Quaternion left, Quaternion right)
    {
        return (left.X * right.X) + (left.Y * right.Y) + (left.Z * right.Z) + (left.W * right.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Conjugate(Quaternion value)
    {
        return new Quaternion(-value.X, -value.Y, -value.Z, value.W);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Inverse(Quaternion value)
    {
        return Conjugate(value) / value.LengthSquared();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Quaternion Normalize(Quaternion value)
    {
        return value / value.Length();
    }

    public static Quaternion CreateFromAxisAngle(Vector3 axis, float angle)
    {
        var (sin, cos) = Maths.SinCos(angle * 0.5f);
        return new Quaternion(axis * sin, cos);
    }

    public static Quaternion CreateFromYawPitchRoll(
        float yaw,
        float pitch,
        float roll)
    {
        var (sinRoll, cosRoll) = Maths.SinCos(roll * 0.5f);
        var (sinPitch, cosPitch) = Maths.SinCos(pitch * 0.5f);
        var (sinYaw, cosYaw) = Maths.SinCos(yaw * 0.5f);
        return new Quaternion(
            (cosYaw * sinPitch * cosRoll) + (sinYaw * cosPitch * sinRoll),
            (sinYaw * cosPitch * cosRoll) - (cosYaw * sinPitch * sinRoll),
            (cosYaw * cosPitch * sinRoll) - (sinYaw * sinPitch * cosRoll),
            (cosYaw * cosPitch * cosRoll) + (sinYaw * sinPitch * sinRoll));
    }

    public static Quaternion CreateFromRotationMatrix(in Matrix4x4 matrix)
    {
        var trace = matrix.M11 + matrix.M22 + matrix.M33;
        if (trace > 0)
        {
            var root = MathF.Sqrt(trace + 1);
            var half = 0.5f / root;
            return new Quaternion(
                (matrix.M23 - matrix.M32) * half,
                (matrix.M31 - matrix.M13) * half,
                (matrix.M12 - matrix.M21) * half,
                root * 0.5f);
        }

        if (matrix.M11 >= matrix.M22 && matrix.M11 >= matrix.M33)
        {
            var root = MathF.Sqrt(1 + matrix.M11 - matrix.M22 - matrix.M33);
            var half = 0.5f / root;
            return new Quaternion(
                root * 0.5f,
                (matrix.M12 + matrix.M21) * half,
                (matrix.M13 + matrix.M31) * half,
                (matrix.M23 - matrix.M32) * half);
        }

        if (matrix.M22 > matrix.M33)
        {
            var root = MathF.Sqrt(1 + matrix.M22 - matrix.M11 - matrix.M33);
            var half = 0.5f / root;
            return new Quaternion(
                (matrix.M21 + matrix.M12) * half,
                root * 0.5f,
                (matrix.M32 + matrix.M23) * half,
                (matrix.M31 - matrix.M13) * half);
        }

        {
            var root = MathF.Sqrt(1 + matrix.M33 - matrix.M11 - matrix.M22);
            var half = 0.5f / root;
            return new Quaternion(
                (matrix.M31 + matrix.M13) * half,
                (matrix.M32 + matrix.M23) * half,
                root * 0.5f,
                (matrix.M12 - matrix.M21) * half);
        }
    }

    public static Quaternion Lerp(
        Quaternion from,
        Quaternion to,
        float amount)
    {
        var toShare = Dot(from, to) >= 0 ? amount : -amount;
        return Normalize((from * (1 - amount)) + (to * toShare));
    }

    public static Quaternion Slerp(
        Quaternion from,
        Quaternion to,
        float amount)
    {
        var cosOfAngle = Dot(from, to);
        var isFlipped = cosOfAngle < 0;
        if (isFlipped)
        {
            cosOfAngle = -cosOfAngle;
        }

        float fromShare;
        float toShare;
        if (cosOfAngle > 1 - SlerpEpsilon)
        {
            fromShare = 1 - amount;
            toShare = amount;
        }
        else
        {
            var angle = Maths.Acos(cosOfAngle);
            var inverseSin = 1 / Maths.Sin(angle);
            fromShare = Maths.Sin((1 - amount) * angle) * inverseSin;
            toShare = Maths.Sin(amount * angle) * inverseSin;
        }

        if (isFlipped)
        {
            toShare = -toShare;
        }

        return (from * fromShare) + (to * toShare);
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

    public readonly bool Equals(Quaternion other)
    {
        return X == other.X && Y == other.Y && Z == other.Z && W == other.W;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> ToVector128(Quaternion value)
    {
        unsafe
        {
            return Unsafe.BitCast<Quaternion, Vector128<float>>(value);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Quaternion FromVector128(Vector128<float> value)
    {
        unsafe
        {
            return Unsafe.BitCast<Vector128<float>, Quaternion>(value);
        }
    }
}
