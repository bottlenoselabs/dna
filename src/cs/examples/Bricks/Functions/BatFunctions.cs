// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class BatFunctions
{
    public const int Width = 40;
    public const int Height = 8;

    private const float FloorToMiddle = 16;

    public static Entity Create(World world, GpuTexture picture)
    {
        var position = new Vector2(0, Room.Inside.Minimum.Y + FloorToMiddle);
        return world.CreateEntity()
            .Set(Transform.Create(position) with { Depth = Depths.Bat })
            .Set(Sprite.Create(picture));
    }
}
