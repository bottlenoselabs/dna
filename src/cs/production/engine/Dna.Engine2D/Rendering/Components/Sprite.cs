// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Sprite
{
    public int Image;
    public Vector2 Size;
    public Vector2 SourceMinimum;
    public Vector2 SourceMaximum;
    public GpuBlend Blend;

    public static Sprite Create(SpriteImage image)
    {
        if (!CheckImage(image))
        {
            return default;
        }

        return new Sprite
        {
            Image = image.Number,
            Size = new Vector2(image.Width, image.Height),
            SourceMaximum = Vector2.One
        };
    }

    public static Sprite Create(
        SpriteImage image,
        Vector2 sourcePosition,
        Vector2 sourceSize)
    {
        if (!CheckImage(image))
        {
            return default;
        }

        var imageSize = new Vector2(image.Width, image.Height);
        return new Sprite
        {
            Image = image.Number,
            Size = sourceSize,
            SourceMinimum = sourcePosition / imageSize,
            SourceMaximum = (sourcePosition + sourceSize) / imageSize
        };
    }

    private static bool CheckImage(SpriteImage image)
    {
        if (image.Number != 0)
        {
            return true;
        }

        Checks.Fail("A Sprite was made with an image that no world has: add it with Sprites.AddImage first."u8);
        return false;
    }
}
