// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public static class Particles
{
    public static void AddSystems(World world, float stepSeconds)
    {
        world.Set(default(ParticleRandom));
        world.AddSystem(new ParticleMoving(world, stepSeconds), SystemPhase.PostUpdate);
    }

    public static void Emit([EndsRef] World world, ParticleBurst burst)
    {
        if (burst.ShortestSeconds <= 0 || burst.LongestSeconds < burst.ShortestSeconds)
        {
            Checks.Fail("A ParticleBurst needs a ShortestSeconds above zero, and a LongestSeconds that isn't below it."u8);
            return;
        }

        var kind = default(EntityKind)
            .With<Transform>()
            .With<WorldTransform>()
            .With<Sprite>()
            .With<Particle>();
        var isAnimated = burst.FrameCount > 1;
        if (isAnimated)
        {
            kind = kind.With<SpriteAnimation>();
        }

        ref var random = ref world.Get<ParticleRandom>().Generator;
        for (var i = 0; i < burst.Count; i++)
        {
            var particle = CreateParticle(burst, ref random);
            var entity = world.CreateEntity(kind)
                .Set(Transform.Create(burst.Position) with { Depth = burst.Depth })
                .Set(burst.Sprite)
                .Set(particle);
            if (isAnimated)
            {
                _ = entity.Set(SpriteAnimation.Create(
                    burst.Sprite,
                    burst.FrameCount,
                    burst.FrameCount / particle.SecondsLeft));
            }
        }
    }

    private static Particle CreateParticle(in ParticleBurst burst, ref RandomGenerator random)
    {
        var angle = random.GetBetween(-burst.SpreadRadians / 2, burst.SpreadRadians / 2);
        var direction = Vector2.TransformNormal(burst.Direction, Matrix3x2.CreateRotation(angle));
        return new Particle
        {
            UnitsPerSecond = direction * random.GetBetween(burst.SlowestUnitsPerSecond, burst.FastestUnitsPerSecond),
            UnitsPerSecondSquared = burst.UnitsPerSecondSquared,
            RadiansPerSecond = random.GetBetween(-burst.MostRadiansPerSecond, burst.MostRadiansPerSecond),
            SecondsLeft = random.GetBetween(burst.ShortestSeconds, burst.LongestSeconds)
        };
    }
}
