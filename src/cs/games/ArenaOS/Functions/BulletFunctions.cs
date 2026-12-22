// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class BulletFunctions
{
    public const int Width = 14;
    public const int Height = 4;
    public const float UnitsPerSecond = 1100;
    public const int MostInAStorm = 10_000;

    private const float GlowStrength = 1.5f;

    public static EntityQuery Query(World world)
    {
        return world.Query<Transform, Velocity, Bullet>();
    }

    public static void Create(
        World world,
        GpuTexture picture,
        Vector2 position,
        Vector2 direction,
        float unitsPerSecond,
        in Bullet bullet)
    {
        var transform = new Transform
        {
            Matrix = new Matrix3x2(
                direction.X,
                direction.Y,
                -direction.Y,
                direction.X,
                position.X,
                position.Y),
            Depth = Depths.Bullets
        };
        var velocity = new Velocity { UnitsPerSecond = direction * unitsPerSecond };
        _ = world.CreateEntity()
            .Set(transform)
            .Set(Sprite.Create(picture))
            .Set(new Glow { Strength = GlowStrength })
            .Set(velocity)
            .Set(bullet)
            .Set(default(CollisionPoint));
    }
}
