// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static partial class Sprites
{
    public const int MaximumImageCount = 1_024;

    public static SpriteImage AddImage(World world, GpuTexture texture)
    {
        if (!world.Has<SpriteImages>())
        {
            world.Set(default(SpriteImages));
        }

        ref var images = ref world.Get<SpriteImages>();
        if (images.Count == MaximumImageCount)
        {
            Checks.Fail("A world's sprites can have at most {0} images, and one more was added."u8, MaximumImageCount);
            return default;
        }

        images.GpuIds[images.Count] = texture.GpuId;
        images.Count++;
        return new SpriteImage(images.Count, texture.Width, texture.Height);
    }
}
