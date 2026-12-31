// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Ray(Vector3 origin, Vector3 direction)
{
    public Vector3 Origin { get; } = origin;

    public Vector3 Direction { get; } = Vector3.Normalize(direction);

    public static Ray CreateFromImage(Vector2 fractionOfImage, in Matrix4x4 worldToImage)
    {
        if (!Matrix4x4.Invert(worldToImage, out var imageToWorld))
        {
            Checks.Fail("A ray needs a matrix that can be inverted, such as a camera's with a perspective."u8);
            return default;
        }

        var x = (fractionOfImage.X * 2) - 1;
        var y = 1 - (fractionOfImage.Y * 2);
        var atDepth0 = Vector4.Transform(new Vector4(x, y, 0, 1), imageToWorld);
        var atDepth1 = Vector4.Transform(new Vector4(x, y, 1, 1), imageToWorld);
        var isDepthReversed = atDepth1.W > atDepth0.W;
        var near = isDepthReversed ? atDepth1 : atDepth0;
        var far = isDepthReversed ? atDepth0 : atDepth1;
        var origin = new Vector3(near.X, near.Y, near.Z) / near.W;
        var direction = new Vector3(far.X, far.Y, far.Z) - (origin * far.W);
        return new Ray(origin, direction);
    }

    public Vector3 GetPoint(float distance)
    {
        return Origin + (Direction * distance);
    }

    public bool TryHit(in Sphere sphere, out float distance)
    {
        var originToCenter = sphere.Center - Origin;
        var distanceToNearestPoint = Vector3.Dot(originToCenter, Direction);
        var nearestPointToCenter = originToCenter - (Direction * distanceToNearestPoint);
        var halfInsideSquared = (sphere.Radius * sphere.Radius) - nearestPointToCenter.LengthSquared();
        if (!(halfInsideSquared >= 0))
        {
            distance = 0;
            return false;
        }

        var halfInside = MathF.Sqrt(halfInsideSquared);
        distance = Math.Max(distanceToNearestPoint - halfInside, 0);
        return distanceToNearestPoint + halfInside >= 0;
    }
}
