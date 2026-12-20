// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct NpcBehavior : ISystem
{
    public const int StepsPerTurn = 56;

    private const int StepsPerJump = 150;
    private const float Pace = 0.5f;
    private const float AimDistance = 100;

    private readonly EntityQuery _targets;

    public NpcBehavior(World world)
    {
        _targets = world.Query<Patrol, Controls, Transform2D>().Without<Hidden>();
    }

    public void Run(World world)
    {
        foreach (var table in _targets)
        {
            var patrols = table.GetSpan<Patrol>();
            var controls = table.GetSpan<Controls>();
            ReadOnlySpan<Transform2D> transforms = table.GetSpan<Transform2D>();
            for (var row = 0; row < patrols.Length; row++)
            {
                ref var patrol = ref patrols[row];
                patrol.StepCount++;
                var isRunningRight = patrol.StepCount / StepsPerTurn % 2 == 0;
                var direction = isRunningRight ? Vector2.UnitX : -Vector2.UnitX;
                var controlsOfTarget = new Controls
                {
                    RunDirection = direction.X * Pace,
                    IsJumping = patrol.StepCount % StepsPerJump == 0,
                    AimAt = transforms[row].Matrix.Translation + (direction * AimDistance)
                };
                controls[row] = controlsOfTarget;
            }
        }
    }

    public void Destroy()
    {
    }
}
