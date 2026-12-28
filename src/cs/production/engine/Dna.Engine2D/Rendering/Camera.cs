// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct Camera
{
    public Vector2 Position;
    public Vector2 Size;

    public readonly Matrix4x4 GetWorldToClip()
    {
        if (Size.X <= 0 || Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero for its matrix: how much of the world it shows."u8);
            return Matrix4x4.Identity;
        }

        var worldToClip = new Vector2(2) / Size;
        var cameraToClip = -Position * worldToClip;
        return new Matrix4x4(
            worldToClip.X,
            0,
            0,
            0,
            0,
            worldToClip.Y,
            0,
            0,
            0,
            0,
            1,
            0,
            cameraToClip.X,
            cameraToClip.Y,
            0,
            1);
    }

    public readonly Vector2 GetWorldPosition(Vector2 positionInImage, Vector2 imageSize)
    {
        if (imageSize.X <= 0 || imageSize.Y <= 0)
        {
            Checks.Fail("A Camera needs an image's size above zero to find where one of its pixels is in the world."u8);
            return Position;
        }

        const float middle = 0.5f;
        var fractionFromTopLeft = positionInImage / imageSize;
        var fractionFromMiddle = new Vector2(fractionFromTopLeft.X - middle, middle - fractionFromTopLeft.Y);
        return Position + (fractionFromMiddle * Size);
    }
}
