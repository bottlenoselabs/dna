// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct Flying : ISystem
{
    private readonly EntityQuery _bullets;

    public Flying(World world)
    {
        _bullets = Bullets.Query(world);
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        var walls = world.Get<Walls>();
        foreach (var table in _bullets)
        {
            var transforms = table.GetSpan<Transform2D>();
            ReadOnlySpan<Velocity> velocities = table.GetSpan<Velocity>();
            var entities = table.GetEntities();
            for (var row = 0; row < transforms.Length; row++)
            {
                ref var matrix = ref transforms[row].Matrix;
                var position = matrix.Translation + (velocities[row].UnitsPerSecond * stepSeconds);
                matrix.Translation = position;
                var isInside = position.X > walls.Minimum.X && position.X < walls.Maximum.X && position.Y > walls.Minimum.Y && position.Y < walls.Maximum.Y;
                if (!isInside)
                {
                    entities[row].Destroy();
                }
            }
        }
    }

    public void Destroy()
    {
    }
}
