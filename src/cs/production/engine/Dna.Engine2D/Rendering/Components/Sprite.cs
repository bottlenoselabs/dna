// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Sprite
{
    [NotState]
    public ulong Image;

    public Vector2 Size;
    public Vector2 SourceMinimum;
    public Vector2 SourceMaximum;
    public GpuBlend Blend;

    public static Sprite Create(GpuTexture image)
    {
        return new Sprite
        {
            Image = image.GpuId,
            Size = new Vector2(image.Width, image.Height),
            SourceMaximum = Vector2.One
        };
    }

    public static Sprite Create(
        GpuTexture image,
        Vector2 sourcePosition,
        Vector2 sourceSize)
    {
        var imageSize = new Vector2(image.Width, image.Height);
        return new Sprite
        {
            Image = image.GpuId,
            Size = sourceSize,
            SourceMinimum = sourcePosition / imageSize,
            SourceMaximum = (sourcePosition + sourceSize) / imageSize
        };
    }
}
