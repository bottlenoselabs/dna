// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct BulletHits : ISystem
{
    public static float BudgetShare => 0.012f;

    private const float PushUnitsPerSecond = 260;
    private const int StepsUntilBack = 120;

    private readonly SpriteImage _sparkImage;
    private readonly SpriteImage _chipImage;
    private readonly Sound _hitSound;
    private readonly Sound _wallHitSound;

    public BulletHits(in WorldImages images, in Sounds sounds)
    {
        _sparkImage = images.Spark;
        _chipImage = images.Chip;
        _hitSound = sounds.Hit;
        _wallHitSound = sounds.WallHit;
    }

    public void Run(World world)
    {
        var endedBullet = default(Entity);
        var hits = world.Get<CollisionHits>().AsSpan();
        foreach (ref readonly var hit in hits)
        {
            var bulletEntity = hit.Point;
            if (!bulletEntity.IsAlive || bulletEntity == endedBullet)
            {
                continue;
            }

            var isBlock = hit.Entity.IsNone;
            var bulletVelocity = bulletEntity.Get<Velocity>().UnitsPerSecond;
            if (isBlock || TryHit(hit.Entity, bulletEntity.Get<Bullet>(), bulletVelocity))
            {
                var isOnCharacter = !isBlock && hit.Entity.Get<Character>().Health > 0;
                if (isOnCharacter)
                {
                    EffectFunctions.CreateSparkOnCharacter(world, _sparkImage, hit.Position, hit.Entity);
                }
                else
                {
                    EffectFunctions.CreateSpark(world, _sparkImage, hit.Position);
                }

                if (bulletEntity.Get<Bullet>().Damage > 0)
                {
                    var volume = world.Get<Camera>().GetSoundVolume(hit.Position);
                    world.Get<SoundQueue>().Play(isBlock ? _wallHitSound : _hitSound, volume);
                    EffectFunctions.EmitChips(
                        world,
                        _chipImage,
                        hit.Position,
                        -Vector2.Normalize(bulletVelocity));
                }

                bulletEntity.Destroy();
                endedBullet = bulletEntity;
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

        if (bullet.IsFromEnemy && entity.Has<Enemy>())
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
