// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct BulletFlying : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.5);

    private const float PushUnitsPerSecond = 260;
    private const int StepsUntilBack = 120;

    private readonly EntityQuery _bullets;

    public BulletFlying(World world)
    {
        _bullets = Bullets.Query(world);
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        ref readonly var blocks = ref world.Get<CollisionBoxes>();
        ref readonly var characters = ref world.Get<CollisionEntities>();
        foreach (var table in _bullets)
        {
            var transforms = table.GetSpan<Transform2D>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            ReadOnlySpan<Bullet> bullets = table.GetSpan<Bullet>();
            var entities = table.GetEntities();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var matrix = ref transforms[row].Matrix;
                var start = matrix.Translation;
                var velocity = velocities[row].UnitsPerSecond;
                var displacement = velocity * stepSeconds;
                var isStopped = blocks.TryHitSegment(start, displacement, out var blockHit);
                var startToStop = isStopped ? blockHit.Position - start : displacement;
                var isCharacterOnTheWay = characters.TryHitSegment(start, startToStop, out var characterHit);
                var isCharacterHit = isCharacterOnTheWay && TryHit(characterHit.Entity, bullets[row], velocity);
                if (isStopped || isCharacterHit)
                {
                    entities[row].Destroy();
                }
                else
                {
                    matrix.Translation += displacement;
                }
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
