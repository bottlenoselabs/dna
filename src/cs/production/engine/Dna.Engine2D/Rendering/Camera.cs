// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
[UsesOnlyArguments]
public struct Camera
{
    private const float FarthestToASide = 0.75f;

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

    public readonly Vector2 GetPositionInImage(Vector2 worldPosition, Vector2 imageSize)
    {
        if (Size.X <= 0 || Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero to find where something in the world is in its image."u8);
            return imageSize / 2;
        }

        const float middle = 0.5f;
        var fractionFromMiddle = (worldPosition - Position) / Size;
        var fractionFromTopLeft = new Vector2(middle + fractionFromMiddle.X, middle - fractionFromMiddle.Y);
        return fractionFromTopLeft * imageSize;
    }

    public readonly Vector2 GetSoundVolume(Vector2 position)
    {
        if (Size.X <= 0 || Size.Y <= 0)
        {
            Checks.Fail("A Camera needs a Size above zero for a sound's volume: how much of the world it shows."u8);
            return Vector2.One;
        }

        var cameraToSound = position - Position;
        var halfSize = Size / 2;
        var outside = Vector2.Max(Vector2.Abs(cameraToSound) - halfSize, Vector2.Zero);
        var nearness = Math.Max(0, 1 - (outside.Length() / Size.X));
        var loudness = nearness * nearness;
        var toTheRight = Math.Clamp(cameraToSound.X / halfSize.X, -1, 1) * FarthestToASide;
        var left = Math.Min(1, 1 - toTheRight);
        var right = Math.Min(1, 1 + toTheRight);
        return new Vector2(left, right) * loudness;
    }
}
