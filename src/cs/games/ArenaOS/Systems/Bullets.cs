// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Bullets : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.2);

    private const float PushUnitsPerSecond = 260;
    private const int StepsUntilBack = 120;

    private readonly EntityQuery _bullets;

    public Bullets(World world)
    {
        _bullets = BulletFunctions.Query(world);
    }

    public void Run(World world)
    {
        EndThoseThatHit(world);
        var stepSeconds = world.Get<StepTime>().Seconds;
        foreach (var table in _bullets)
        {
            var transforms = table.GetSpan<Transform2D>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var matrix = ref transforms[row].Matrix;
                matrix.Translation += velocities[row].UnitsPerSecond * stepSeconds;
            }
        }
    }

    public void Destroy()
    {
    }

    private static void EndThoseThatHit(World world)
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
