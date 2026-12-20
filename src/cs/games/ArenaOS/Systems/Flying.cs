// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Flying : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.5);

    private readonly EntityQuery _bullets;

    public Flying(World world)
    {
        _bullets = Bullets.Query(world);
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        ref readonly var blocks = ref world.Get<CollisionBoxes>();
        foreach (var table in _bullets)
        {
            var transforms = table.GetSpan<Transform2D>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            var entities = table.GetEntities();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var matrix = ref transforms[row].Matrix;
                var displacement = velocities[row].UnitsPerSecond * stepSeconds;
                if (blocks.TryHitSegment(matrix.Translation, displacement, out _))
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
}
