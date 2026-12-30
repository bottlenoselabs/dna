// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Intrinsics;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[StructLayout(LayoutKind.Sequential)]
public struct Matrix4x4
{
    public float M11;
    public float M12;
    public float M13;
    public float M14;
    public float M21;
    public float M22;
    public float M23;
    public float M24;
    public float M31;
    public float M32;
    public float M33;
    public float M34;
    public float M41;
    public float M42;
    public float M43;
    public float M44;

    public Matrix4x4(
        float m11,
        float m12,
        float m13,
        float m14,
        float m21,
        float m22,
        float m23,
        float m24,
        float m31,
        float m32,
        float m33,
        float m34,
        float m41,
        float m42,
        float m43,
        float m44)
    {
        M11 = m11;
        M12 = m12;
        M13 = m13;
        M14 = m14;
        M21 = m21;
        M22 = m22;
        M23 = m23;
        M24 = m24;
        M31 = m31;
        M32 = m32;
        M33 = m33;
        M34 = m34;
        M41 = m41;
        M42 = m42;
        M43 = m43;
        M44 = m44;
    }

    public static Matrix4x4 Identity => CreateScale(1);

    public Vector3 Translation
    {
        readonly get => new(M41, M42, M43);
        set => (M41, M42, M43) = (value.X, value.Y, value.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix4x4 operator *(in Matrix4x4 left, in Matrix4x4 right)
    {
        var (row1, row2, row3, row4) = (right.Row(0), right.Row(1), right.Row(2), right.Row(3));
        return new Matrix4x4(
            Combine(left.M11, left.M12, left.M13, left.M14, row1, row2, row3, row4),
            Combine(left.M21, left.M22, left.M23, left.M24, row1, row2, row3, row4),
            Combine(left.M31, left.M32, left.M33, left.M34, row1, row2, row3, row4),
            Combine(left.M41, left.M42, left.M43, left.M44, row1, row2, row3, row4));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix4x4 operator *(in Matrix4x4 left, float right)
    {
        var scale = Vector128.Create(right);
        return new Matrix4x4(
            left.Row(0) * scale,
            left.Row(1) * scale,
            left.Row(2) * scale,
            left.Row(3) * scale);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix4x4 operator +(in Matrix4x4 left, in Matrix4x4 right)
    {
        return new Matrix4x4(
            left.Row(0) + right.Row(0),
            left.Row(1) + right.Row(1),
            left.Row(2) + right.Row(2),
            left.Row(3) + right.Row(3));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix4x4 operator -(in Matrix4x4 left, in Matrix4x4 right)
    {
        return new Matrix4x4(
            left.Row(0) - right.Row(0),
            left.Row(1) - right.Row(1),
            left.Row(2) - right.Row(2),
            left.Row(3) - right.Row(3));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Matrix4x4 operator -(in Matrix4x4 value)
    {
        return new Matrix4x4(
            -value.Row(0),
            -value.Row(1),
            -value.Row(2),
            -value.Row(3));
    }

    public static bool operator ==(in Matrix4x4 left, in Matrix4x4 right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(in Matrix4x4 left, in Matrix4x4 right)
    {
        return !left.Equals(right);
    }

    public static Matrix4x4 Add(in Matrix4x4 left, in Matrix4x4 right)
    {
        return left + right;
    }

    public static Matrix4x4 Subtract(in Matrix4x4 left, in Matrix4x4 right)
    {
        return left - right;
    }

    public static Matrix4x4 Multiply(in Matrix4x4 left, in Matrix4x4 right)
    {
        return left * right;
    }

    public static Matrix4x4 Multiply(in Matrix4x4 left, float right)
    {
        return left * right;
    }

    public static Matrix4x4 Negate(in Matrix4x4 value)
    {
        return -value;
    }

    public static Matrix4x4 CreateTranslation(Vector3 position)
    {
        return CreateTranslation(position.X, position.Y, position.Z);
    }

    public static Matrix4x4 CreateTranslation(
        float x,
        float y,
        float z)
    {
        return new Matrix4x4(
            1,
            0,
            0,
            0,
            0,
            1,
            0,
            0,
            0,
            0,
            1,
            0,
            x,
            y,
            z,
            1);
    }

    public static Matrix4x4 CreateScale(float scale)
    {
        return CreateScale(scale, scale, scale);
    }

    public static Matrix4x4 CreateScale(Vector3 scales)
    {
        return CreateScale(scales.X, scales.Y, scales.Z);
    }

    public static Matrix4x4 CreateScale(
        float x,
        float y,
        float z)
    {
        return new Matrix4x4(
            x,
            0,
            0,
            0,
            0,
            y,
            0,
            0,
            0,
            0,
            z,
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateRotationX(float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Matrix4x4(
            1,
            0,
            0,
            0,
            0,
            cos,
            sin,
            0,
            0,
            -sin,
            cos,
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateRotationY(float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Matrix4x4(
            cos,
            0,
            -sin,
            0,
            0,
            1,
            0,
            0,
            sin,
            0,
            cos,
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateRotationZ(float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Matrix4x4(
            cos,
            sin,
            0,
            0,
            -sin,
            cos,
            0,
            0,
            0,
            0,
            1,
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateFromAxisAngle(Vector3 axis, float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        var (x, y, z) = (axis.X, axis.Y, axis.Z);
        var (xx, yy, zz) = (x * x, y * y, z * z);
        var (xy, xz, yz) = (x * y, x * z, y * z);
        return new Matrix4x4(
            xx + (cos * (1 - xx)),
            xy - (cos * xy) + (sin * z),
            xz - (cos * xz) - (sin * y),
            0,
            xy - (cos * xy) - (sin * z),
            yy + (cos * (1 - yy)),
            yz - (cos * yz) + (sin * x),
            0,
            xz - (cos * xz) + (sin * y),
            yz - (cos * yz) - (sin * x),
            zz + (cos * (1 - zz)),
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateFromQuaternion(Quaternion rotation)
    {
        var (x, y, z, w) = (rotation.X, rotation.Y, rotation.Z, rotation.W);
        var (xx, yy, zz) = (x * x, y * y, z * z);
        var (xy, xz, yz) = (x * y, x * z, y * z);
        var (wx, wy, wz) = (w * x, w * y, w * z);
        return new Matrix4x4(
            1 - (2 * (yy + zz)),
            2 * (xy + wz),
            2 * (xz - wy),
            0,
            2 * (xy - wz),
            1 - (2 * (zz + xx)),
            2 * (yz + wx),
            0,
            2 * (xz + wy),
            2 * (yz - wx),
            1 - (2 * (yy + xx)),
            0,
            0,
            0,
            0,
            1);
    }

    public static Matrix4x4 CreateFromYawPitchRoll(
        float yaw,
        float pitch,
        float roll)
    {
        return CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll));
    }

    public static Matrix4x4 CreatePerspectiveFieldOfView(
        float fieldOfView,
        float aspectRatio,
        float nearDistance,
        float farDistance)
    {
        var isFieldOfViewValid = fieldOfView is > 0 and < MathF.PI;
        var areDistancesValid = nearDistance is > 0 and < float.PositiveInfinity && farDistance > 0 && nearDistance != farDistance;
        if (!isFieldOfViewValid || !areDistancesValid)
        {
            Checks.Fail("A perspective needs a field of view between 0 and pi, and two different distances above 0. Only the last one can be infinite."u8);
            return default;
        }

        var height = 1 / Maths.Tan(fieldOfView * 0.5f);
        var range = float.IsPositiveInfinity(farDistance) ? -1 : farDistance / (nearDistance - farDistance);
        return new Matrix4x4(
            height / aspectRatio,
            0,
            0,
            0,
            0,
            height,
            0,
            0,
            0,
            0,
            range,
            -1,
            0,
            0,
            range * nearDistance,
            0);
    }

    public static Matrix4x4 CreateOrthographic(
        float width,
        float height,
        float nearDistance,
        float farDistance)
    {
        var range = 1 / (nearDistance - farDistance);
        return new Matrix4x4(
            2 / width,
            0,
            0,
            0,
            0,
            2 / height,
            0,
            0,
            0,
            0,
            range,
            0,
            0,
            0,
            range * nearDistance,
            1);
    }

    public static Matrix4x4 CreateOrthographicOffCenter(
        float left,
        float right,
        float bottom,
        float top,
        float nearDistance,
        float farDistance)
    {
        var range = 1 / (nearDistance - farDistance);
        return new Matrix4x4(
            2 / (right - left),
            0,
            0,
            0,
            0,
            2 / (top - bottom),
            0,
            0,
            0,
            0,
            range,
            0,
            (left + right) / (left - right),
            (top + bottom) / (bottom - top),
            range * nearDistance,
            1);
    }

    public static Matrix4x4 CreateLookAt(
        Vector3 cameraPosition,
        Vector3 cameraTarget,
        Vector3 cameraUp)
    {
        var backwards = Vector3.Normalize(cameraPosition - cameraTarget);
        var right = Vector3.Normalize(Vector3.Cross(cameraUp, backwards));
        var up = Vector3.Cross(backwards, right);
        return new Matrix4x4(
            right.X,
            up.X,
            backwards.X,
            0,
            right.Y,
            up.Y,
            backwards.Y,
            0,
            right.Z,
            up.Z,
            backwards.Z,
            0,
            -Vector3.Dot(right, cameraPosition),
            -Vector3.Dot(up, cameraPosition),
            -Vector3.Dot(backwards, cameraPosition),
            1);
    }

    public static Matrix4x4 Transpose(in Matrix4x4 matrix)
    {
        return new Matrix4x4(
            matrix.M11,
            matrix.M21,
            matrix.M31,
            matrix.M41,
            matrix.M12,
            matrix.M22,
            matrix.M32,
            matrix.M42,
            matrix.M13,
            matrix.M23,
            matrix.M33,
            matrix.M43,
            matrix.M14,
            matrix.M24,
            matrix.M34,
            matrix.M44);
    }

    public static Matrix4x4 Lerp(
        in Matrix4x4 from,
        in Matrix4x4 to,
        float amount)
    {
        var fromShare = Vector128.Create(1 - amount);
        var toShare = Vector128.Create(amount);
        return new Matrix4x4(
            (from.Row(0) * fromShare) + (to.Row(0) * toShare),
            (from.Row(1) * fromShare) + (to.Row(1) * toShare),
            (from.Row(2) * fromShare) + (to.Row(2) * toShare),
            (from.Row(3) * fromShare) + (to.Row(3) * toShare));
    }

    public static bool Invert(in Matrix4x4 matrix, out Matrix4x4 result)
    {
        var (a, b, c, d) = (matrix.M11, matrix.M12, matrix.M13, matrix.M14);
        var (e, f, g, h) = (matrix.M21, matrix.M22, matrix.M23, matrix.M24);
        var (i, j, k, l) = (matrix.M31, matrix.M32, matrix.M33, matrix.M34);
        var (m, n, o, p) = (matrix.M41, matrix.M42, matrix.M43, matrix.M44);

        var kpLo = (k * p) - (l * o);
        var jpLn = (j * p) - (l * n);
        var joKn = (j * o) - (k * n);
        var ipLm = (i * p) - (l * m);
        var ioKm = (i * o) - (k * m);
        var inJm = (i * n) - (j * m);

        var a11 = (f * kpLo) - (g * jpLn) + (h * joKn);
        var a12 = -((e * kpLo) - (g * ipLm) + (h * ioKm));
        var a13 = (e * jpLn) - (f * ipLm) + (h * inJm);
        var a14 = -((e * joKn) - (f * ioKm) + (g * inJm));

        var determinant = (a * a11) + (b * a12) + (c * a13) + (d * a14);
        if (MathF.Abs(determinant) < float.Epsilon)
        {
            result = new Matrix4x4(Vector128.Create(float.NaN), Vector128.Create(float.NaN), Vector128.Create(float.NaN), Vector128.Create(float.NaN));
            return false;
        }

        var inverse = 1 / determinant;

        var gpHo = (g * p) - (h * o);
        var fpHn = (f * p) - (h * n);
        var foGn = (f * o) - (g * n);
        var epHm = (e * p) - (h * m);
        var eoGm = (e * o) - (g * m);
        var enFm = (e * n) - (f * m);

        var glHk = (g * l) - (h * k);
        var flHj = (f * l) - (h * j);
        var fkGj = (f * k) - (g * j);
        var elHi = (e * l) - (h * i);
        var ekGi = (e * k) - (g * i);
        var ejFi = (e * j) - (f * i);

        result = new Matrix4x4(
            a11 * inverse,
            -((b * kpLo) - (c * jpLn) + (d * joKn)) * inverse,
            ((b * gpHo) - (c * fpHn) + (d * foGn)) * inverse,
            -((b * glHk) - (c * flHj) + (d * fkGj)) * inverse,
            a12 * inverse,
            ((a * kpLo) - (c * ipLm) + (d * ioKm)) * inverse,
            -((a * gpHo) - (c * epHm) + (d * eoGm)) * inverse,
            ((a * glHk) - (c * elHi) + (d * ekGi)) * inverse,
            a13 * inverse,
            -((a * jpLn) - (b * ipLm) + (d * inJm)) * inverse,
            ((a * fpHn) - (b * epHm) + (d * enFm)) * inverse,
            -((a * flHj) - (b * elHi) + (d * ejFi)) * inverse,
            a14 * inverse,
            ((a * joKn) - (b * ioKm) + (c * inJm)) * inverse,
            -((a * foGn) - (b * eoGm) + (c * enFm)) * inverse,
            ((a * fkGj) - (b * ekGi) + (c * ejFi)) * inverse);
        return true;
    }

    public readonly float Determinant
    {
        get
        {
            var kpLo = (M33 * M44) - (M34 * M43);
            var jpLn = (M32 * M44) - (M34 * M42);
            var joKn = (M32 * M43) - (M33 * M42);
            var ipLm = (M31 * M44) - (M34 * M41);
            var ioKm = (M31 * M43) - (M33 * M41);
            var inJm = (M31 * M42) - (M32 * M41);
            return (M11 * ((M22 * kpLo) - (M23 * jpLn) + (M24 * joKn)))
                - (M12 * ((M21 * kpLo) - (M23 * ipLm) + (M24 * ioKm)))
                + (M13 * ((M21 * jpLn) - (M22 * ipLm) + (M24 * inJm)))
                - (M14 * ((M21 * joKn) - (M22 * ioKm) + (M23 * inJm)));
        }
    }

    public readonly bool Equals(in Matrix4x4 other)
    {
        return Vector128.EqualsAll(Row(0), other.Row(0)) && Vector128.EqualsAll(Row(1), other.Row(1)) && Vector128.EqualsAll(Row(2), other.Row(2)) && Vector128.EqualsAll(Row(3), other.Row(3));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Vector128<float> Combine(
        float x,
        float y,
        float z,
        float w,
        in Matrix4x4 matrix)
    {
        return Combine(x, y, z, w, matrix.Row(0), matrix.Row(1), matrix.Row(2), matrix.Row(3));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector128<float> Combine(
        float x,
        float y,
        float z,
        float w,
        Vector128<float> row1,
        Vector128<float> row2,
        Vector128<float> row3,
        Vector128<float> row4)
    {
        return (Vector128.Create(x) * row1) + (Vector128.Create(y) * row2) + (Vector128.Create(z) * row3) + (Vector128.Create(w) * row4);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Matrix4x4(
        Vector128<float> row1,
        Vector128<float> row2,
        Vector128<float> row3,
        Vector128<float> row4)
    {
        this = default;
        unsafe
        {
            row1.StoreUnsafe(ref M11);
            row2.StoreUnsafe(ref M21);
            row3.StoreUnsafe(ref M31);
            row4.StoreUnsafe(ref M41);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly Vector128<float> Row(int index)
    {
        unsafe
        {
            return index switch
            {
                0 => Vector128.LoadUnsafe(in M11),
                1 => Vector128.LoadUnsafe(in M21),
                2 => Vector128.LoadUnsafe(in M31),
                _ => Vector128.LoadUnsafe(in M41)
            };
        }
    }
}
