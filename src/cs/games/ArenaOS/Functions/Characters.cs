// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Characters
{
    public const int Width = 28;
    public const int Height = 48;

    public static readonly Vector2 HalfSize = new Vector2(Width, Height) / 2;

    public static Entity Create(
        World world,
        GpuTexture picture,
        Vector2 position)
    {
        var transform = Transform2D.Create(position) with { Depth = Depths.Characters };
        var character = new Character { AimDirection = Vector2.UnitX };
        return world.CreateEntity()
            .Set(transform)
            .Set(Sprite.Create(picture))
            .Set(character)
            .Set(default(Controls))
            .Set(default(Velocity));
    }
}
