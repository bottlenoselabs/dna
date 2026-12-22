// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Shooting : ISystem
{
    private const int StepsBetweenShots = 6;
    private const float MuzzleDistance = 22;
    private const float NearestAimSquared = 1;
    private const int Damage = 1;

    private readonly EntityQuery _characters;
    private readonly GpuTexture _bulletPicture;
    private readonly GpuTexture _flashPicture;
    private readonly GpuTexture _smokePicture;

    public Shooting(
        World world,
        GpuTexture bulletPicture,
        GpuTexture flashPicture,
        GpuTexture smokePicture)
    {
        _characters = world.Query<Controls, Character, Transform>().Without<Hidden>();
        _bulletPicture = bulletPicture;
        _flashPicture = flashPicture;
        _smokePicture = smokePicture;
    }

    public void Run(World world)
    {
        foreach (var table in _characters)
        {
            ReadOnlySpan<Controls> controls = table.GetSpan<Controls>();
            var characters = table.GetSpan<Character>();
            var transforms = table.GetSpan<Transform>();
            var entities = table.GetEntities();
            for (var row = 0; row < characters.Length; row++)
            {
                ref var character = ref characters[row];
                ref var matrix = ref transforms[row].Matrix;
                var position = matrix.Translation;
                var characterToAim = controls[row].AimAt - position;
                if (characterToAim.LengthSquared() > NearestAimSquared)
                {
                    character.AimDirection = Vector2.Normalize(characterToAim);
                }

                matrix = CharacterFunctions.GetMatrix(position, character);
                character.StepsUntilNextShot = Math.Max(0, character.StepsUntilNextShot - 1);
                if (!controls[row].IsShooting || character.StepsUntilNextShot > 0)
                {
                    continue;
                }

                character.StepsUntilNextShot = StepsBetweenShots;
                var muzzle = position + (character.AimDirection * MuzzleDistance);
                var bullet = new Bullet
                {
                    Shooter = entities[row],
                    Damage = Damage
                };
                BulletFunctions.Create(
                    world,
                    _bulletPicture,
                    muzzle,
                    character.AimDirection,
                    BulletFunctions.UnitsPerSecond,
                    bullet);
                EffectFunctions.CreateFlash(world, _flashPicture, character.GunArm);
                EffectFunctions.EmitSmoke(
                    world,
                    _smokePicture,
                    muzzle,
                    character.AimDirection);
            }
        }
    }

    public void Destroy()
    {
    }
}
