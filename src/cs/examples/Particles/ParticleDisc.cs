// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Particles;

internal static class ParticleDisc
{
    private const float AngleBetweenParticles = 2.3999632f;

    public static void Fill(
        Span<Particle> particles,
        Vector2 center,
        float radius)
    {
        for (var i = 0; i < particles.Length; i++)
        {
            var distance = radius * MathF.Sqrt((i + 1f) / particles.Length);
            var (sine, cosine) = MathF.SinCos(i * AngleBetweenParticles);
            var placeInDisc = new Vector2(cosine, sine) * distance;
            particles[i] = new Particle
            {
                PlaceInDisc = placeInDisc,
                Position = center + placeInDisc
            };
        }
    }
}
