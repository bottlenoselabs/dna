// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Sprite
{
    public ulong Picture;
    public Vector2 Size;
    public Vector2 SourceMinimum;
    public Vector2 SourceMaximum;
    public GpuBlend Blend;

    public static Sprite Create(GpuTexture picture)
    {
        return new Sprite
        {
            Picture = picture.GpuId,
            Size = new Vector2(picture.Width, picture.Height),
            SourceMaximum = Vector2.One
        };
    }

    public static Sprite Create(
        GpuTexture picture,
        Vector2 sourcePosition,
        Vector2 sourceSize)
    {
        var pictureSize = new Vector2(picture.Width, picture.Height);
        return new Sprite
        {
            Picture = picture.GpuId,
            Size = sourceSize,
            SourceMinimum = sourcePosition / pictureSize,
            SourceMaximum = (sourcePosition + sourceSize) / pictureSize
        };
    }
}
