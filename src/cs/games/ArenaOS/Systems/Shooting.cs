// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Shooting : ISystem
{
    public static float BudgetShare => 0.006f;

    private const float MuzzleDistance = 22;
    private const float NearestAimSquared = 1;

    private readonly EntityQuery _characters;
    private readonly SpriteImage _bulletImage;
    private readonly SpriteImage _flashImage;
    private readonly SpriteImage _smokeImage;
    private readonly Sound _sound;

    public Shooting(
        World world,
        in WorldImages images,
        Sound sound)
    {
        _characters = world.Query<Controls, Character, Gun>().With<Transform>().Without<Hidden>();
        _bulletImage = images.Bullet;
        _flashImage = images.Flash;
        _smokeImage = images.Smoke;
        _sound = sound;
    }

    public void Run(World world)
    {
        foreach (var table in _characters)
        {
            ReadOnlySpan<Controls> controls = table.GetSpan<Controls>();
            var characters = table.GetSpan<Character>();
            var guns = table.GetSpan<Gun>();
            var transforms = table.GetSpan<Transform>();
            var entities = table.GetEntities();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                ref var gun = ref guns[row];
                ref var matrix = ref transforms[row].Matrix;
                var position = matrix.Translation;
                var characterToAim = controls[row].AimAt - position;
                if (characterToAim.LengthSquared() > NearestAimSquared)
                {
                    character.AimDirection = Vector2.Normalize(characterToAim);
                }

                matrix = CharacterFunctions.GetMatrix(position, character);
                gun.StepsUntilNextShot = Math.Max(0, gun.StepsUntilNextShot - 1);
                if (!controls[row].IsShooting || gun.StepsUntilNextShot > 0)
                {
                    continue;
                }

                gun.StepsUntilNextShot = gun.StepsBetweenShots;
                var muzzle = position + (character.AimDirection * MuzzleDistance);
                var bullet = new Bullet
                {
                    Shooter = entities[row],
                    Damage = gun.Damage,
                    IsFromEnemy = entities[row].Has<Enemy>()
                };
                BulletFunctions.Create(
                    world,
                    _bulletImage,
                    muzzle,
                    character.AimDirection,
                    gun.BulletUnitsPerSecond,
                    bullet);
                world.Get<SoundQueue>().Play(_sound, world.Get<Camera>().GetSoundVolume(muzzle));
                if (character.GunArm.IsAlive)
                {
                    EffectFunctions.CreateFlash(world, _flashImage, character.GunArm);
                }

                EffectFunctions.EmitSmoke(
                    world,
                    _smokeImage,
                    muzzle,
                    character.AimDirection);
            }
        }
    }

    public void Destroy()
    {
    }
}
