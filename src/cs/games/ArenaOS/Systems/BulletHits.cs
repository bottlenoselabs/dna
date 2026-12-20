// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct BulletHits : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.2);

    private const float PushUnitsPerSecond = 260;
    private const int StepsUntilBack = 120;

    public void Run(World world)
    {
        foreach (ref readonly var hit in world.Get<CollisionHits>().AsSpan())
        {
            var bulletEntity = hit.Point;
            if (!bulletEntity.IsAlive)
            {
                continue;
            }

            var isBlock = hit.Entity.IsNone;
            var bulletVelocity = bulletEntity.Get<Velocity>().UnitsPerSecond;
            if (isBlock || TryHit(hit.Entity, bulletEntity.Get<Bullet>(), bulletVelocity))
            {
                bulletEntity.Destroy();
            }
        }
    }

    public void Destroy()
    {
    }

    private static bool TryHit(
        Entity entity,
        in Bullet bullet,
        Vector2 bulletVelocity)
    {
        if (entity == bullet.Shooter || !entity.IsAlive)
        {
            return false;
        }

        ref var character = ref entity.Get<Character>();
        if (character.Health <= 0)
        {
            return false;
        }

        if (bullet.Damage == 0)
        {
            return true;
        }

        character.Health -= bullet.Damage;
        character.PushUnitsPerSecond = Vector2.Normalize(bulletVelocity).X * PushUnitsPerSecond;
        if (character.Health <= 0)
        {
            character.StepsUntilBack = StepsUntilBack;
            _ = entity.Add<Hidden>();
        }

        return true;
    }
}
