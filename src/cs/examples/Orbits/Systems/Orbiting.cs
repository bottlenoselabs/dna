// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Orbits;

internal readonly struct Orbiting : ISystem
{
    private const int DepthInFront = 1;
    private const int DepthBehind = -1;

    private readonly EntityQuery _orbits;

    public Orbiting(World world)
    {
        _orbits = world.Query<Orbit, Transform2D>();
    }

    public void Run(World world)
    {
        var stepSeconds = world.Get<StepTime>().Seconds;
        foreach (var table in _orbits)
        {
            var orbits = table.GetSpan<Orbit>();
            var transforms = table.GetSpan<Transform2D>();
            for (var row = 0; row < orbits.Length; row++)
            {
                ref var orbit = ref orbits[row];
                var angle = orbit.Angle + (orbit.RadiansPerSecond * stepSeconds);
                if (angle > MathF.Tau)
                {
                    angle -= MathF.Tau;
                }
                else if (angle < 0)
                {
                    angle += MathF.Tau;
                }

                orbit.Angle = angle;
                var (sin, cos) = Maths.SinCos(angle);
                ref var transform = ref transforms[row];
                transform.Matrix.Translation = new Vector2(cos, sin) * orbit.Radius;
                transform.Depth = sin < 0 ? DepthInFront : DepthBehind;
            }
        }
    }

    public void Destroy()
    {
    }
}
