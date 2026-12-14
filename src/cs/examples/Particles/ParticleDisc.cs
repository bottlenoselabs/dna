// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

internal static class ParticleDisc
{
    private const float AngleBetweenParticles = 2.3999632f;
    private const float Radius = 600;
    private const float PixelsPerSecond = 500;

    public static void Fill(Span<Particle> particles, Vector2 center)
    {
        for (var i = 0; i < particles.Length; i++)
        {
            var distance = MathF.Sqrt((i + 1f) / particles.Length);
            var (sine, cosine) = MathF.SinCos(i * AngleBetweenParticles);
            var outwards = new Vector2(cosine, sine);
            var sideways = new Vector2(-sine, cosine);
            particles[i] = new Particle
            {
                Position = center + (outwards * distance * Radius),
                Velocity = sideways * distance * PixelsPerSecond
            };
        }
    }
}
