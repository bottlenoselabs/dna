// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct ParticleMoving : ISystem
{
    public static float BudgetShare => 0.03f;

    private readonly EntityQuery _particles;
    private readonly float _stepSeconds;

    public ParticleMoving(World world, float stepSeconds)
    {
        _particles = world.Query<Particle, Transform>();
        _stepSeconds = stepSeconds;
    }

    public void Run(World world)
    {
        foreach (var table in _particles)
        {
            var particles = table.GetSpan<Particle>();
            var transforms = table.GetSpan<Transform>();
            var entities = table.GetEntities();
            for (var row = 0; row < particles.Length; row++)
            {
                ref var particle = ref particles[row];
                if (particle.SecondsLeft <= 0)
                {
                    entities[row].Destroy();
                    continue;
                }

                particle.SecondsLeft -= _stepSeconds;
                Move(ref particle, ref transforms[row].Matrix);
            }
        }
    }

    public void Destroy()
    {
    }

    private void Move(ref Particle particle, ref Matrix3x2 matrix)
    {
        particle.UnitsPerSecond += particle.UnitsPerSecondSquared * _stepSeconds;
        var position = matrix.Translation + (particle.UnitsPerSecond * _stepSeconds);
        if (particle.RadiansPerSecond != 0)
        {
            matrix *= Matrix3x2.CreateRotation(particle.RadiansPerSecond * _stepSeconds);
        }

        matrix.Translation = position;
    }
}
