// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Maths
{
    private const float SlerpEpsilon = 1e-6f;

    public static Matrix3x2 Matrix3x2Rotation(float angle)
    {
        var (sin, cos) = SinCos(angle);
        return new Matrix3x2(
            cos,
            sin,
            -sin,
            cos,
            0,
            0);
    }

    public static Matrix4x4 Matrix4x4RotationX(float angle)
    {
        var (sin, cos) = SinCos(angle);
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

    public static Matrix4x4 Matrix4x4RotationY(float angle)
    {
        var (sin, cos) = SinCos(angle);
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

    public static Matrix4x4 Matrix4x4RotationZ(float angle)
    {
        var (sin, cos) = SinCos(angle);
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

    public static Matrix4x4 Matrix4x4FromAxisAngle(
        Vector3 axis,
        float angle)
    {
        var (sin, cos) = SinCos(angle);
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

    public static Matrix4x4 Matrix4x4FromYawPitchRoll(
        float yaw,
        float pitch,
        float roll)
    {
        var rotation = QuaternionFromYawPitchRoll(yaw, pitch, roll);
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

    public static Matrix4x4 Matrix4x4PerspectiveFieldOfView(
        float fieldOfView,
        float aspectRatio,
        float nearDistance,
        float farDistance)
    {
        if (!(fieldOfView > 0 && fieldOfView < MathF.PI && nearDistance > 0 && farDistance > nearDistance))
        {
            Checks.Fail(
                "A perspective needs a field of view between 0 and pi, and distances with 0 < near < far, not {0}, {1} and {2}."u8,
                fieldOfView,
                nearDistance,
                farDistance);
            return default;
        }

        var height = 1 / Tan(fieldOfView * 0.5f);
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

    public static Quaternion QuaternionFromAxisAngle(
        Vector3 axis,
        float angle)
    {
        var (sin, cos) = SinCos(angle * 0.5f);
        return new Quaternion(
            axis.X * sin,
            axis.Y * sin,
            axis.Z * sin,
            cos);
    }

    public static Quaternion QuaternionFromYawPitchRoll(
        float yaw,
        float pitch,
        float roll)
    {
        var (sinRoll, cosRoll) = SinCos(roll * 0.5f);
        var (sinPitch, cosPitch) = SinCos(pitch * 0.5f);
        var (sinYaw, cosYaw) = SinCos(yaw * 0.5f);
        return new Quaternion(
            (cosYaw * sinPitch * cosRoll) + (sinYaw * cosPitch * sinRoll),
            (sinYaw * cosPitch * cosRoll) - (cosYaw * sinPitch * sinRoll),
            (cosYaw * cosPitch * sinRoll) - (sinYaw * sinPitch * cosRoll),
            (cosYaw * cosPitch * cosRoll) + (sinYaw * sinPitch * sinRoll));
    }

    public static Quaternion QuaternionSlerp(
        Quaternion from,
        Quaternion to,
        float amount)
    {
        var cosOfAngle = (from.X * to.X) + (from.Y * to.Y) + (from.Z * to.Z) + (from.W * to.W);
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
            var angle = Acos(cosOfAngle);
            var inverseSin = 1 / Sin(angle);
            fromShare = Sin((1 - amount) * angle) * inverseSin;
            toShare = Sin(amount * angle) * inverseSin;
        }

        if (isFlipped)
        {
            toShare = -toShare;
        }

        return new Quaternion(
            (from.X * fromShare) + (to.X * toShare),
            (from.Y * fromShare) + (to.Y * toShare),
            (from.Z * fromShare) + (to.Z * toShare),
            (from.W * fromShare) + (to.W * toShare));
    }
}
