// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal struct Storming : ISystem
{
    private const int MostBulletsPerStep = 256;
    private const float GoldenAngle = 2.3999632f;
    private const float SlowestUnitsPerSecond = 160;
    private const float UnitsPerSecondBetweenSpeeds = 40;
    private const int SpeedCount = 8;

    private readonly EntityQuery _bullets;
    private readonly GpuTexture _bulletPicture;
    private float _angle;
    private int _madeCount;

    public Storming(World world, GpuTexture bulletPicture)
    {
        _bullets = BulletFunctions.Query(world);
        _bulletPicture = bulletPicture;
        _angle = 0;
        _madeCount = 0;
    }

    public void Run(World world)
    {
        ref readonly var storm = ref world.Get<BulletStorm>();
        if (!storm.IsOn)
        {
            return;
        }

        var missingCount = storm.Count - _bullets.Count;
        var count = Math.Min(missingCount, MostBulletsPerStep);
        for (var i = 0; i < count; i++)
        {
            _angle += GoldenAngle;
            if (_angle > MathF.Tau)
            {
                _angle -= MathF.Tau;
            }

            var (sin, cos) = Maths.SinCos(_angle);
            var unitsPerSecond = SlowestUnitsPerSecond + (_madeCount % SpeedCount * UnitsPerSecondBetweenSpeeds);
            _madeCount++;
            BulletFunctions.Create(
                world,
                _bulletPicture,
                Vector2.Zero,
                new Vector2(cos, sin),
                unitsPerSecond,
                default);
        }
    }

    public readonly void Destroy()
    {
    }
}
