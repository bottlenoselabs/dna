// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Bullets : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    private readonly EntityQuery _bullets;

    public Bullets(World world)
    {
        _bullets = BulletFunctions.Query(world);
    }

    public void Run(World world)
    {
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
}
