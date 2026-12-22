// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Bricks;

internal static class BallFunctions
{
    public const int Size = 8;

    private const float UnitsPerSecond = 220;
    private const float MostSidewaysOffBat = 1.2f;

    public static Entity Create(World world, in Pictures pictures)
    {
        var ball = world.CreateEntity()
            .Set(Transform.Identity with { Depth = Depths.Ball })
            .Set(Sprite.Create(pictures.Get(Picture.Ball)))
            .Set(new Ball { IsOnBat = true });
        var glow = Sprite.Create(pictures.Get(Picture.Glow)) with { Blend = GpuBlend.Alpha };
        _ = world.CreateEntity()
            .Set(Transform.Identity with { Depth = Depths.Glow - Depths.Ball })
            .Set(glow)
            .Add<ChildOf>(ball);
        return ball;
    }

    public static Vector2 GetVelocityOffBat(float batToBall)
    {
        const float reach = (BatFunctions.Width + Size) / 2f;
        var sideways = Math.Clamp(batToBall / reach, -1, 1) * MostSidewaysOffBat;
        return Vector2.Normalize(new Vector2(sideways, 1)) * UnitsPerSecond;
    }
}
