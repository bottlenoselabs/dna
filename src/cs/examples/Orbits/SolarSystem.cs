// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Orbits;

internal static class SolarSystem
{
    public const int PlanetCount = 100;
    public const int MoonsPerPlanet = 99;

    private const float SunSize = 90;
    private const float SunGlowSize = 420;
    private const int SunGlowDepth = -3;
    private const float NearestPlanetRadius = 120;
    private const float BetweenPlanets = 5.5f;
    private const float PlanetSpeed = 40;
    private const float GoldenAngle = 2.3999632f;
    private const float NearestMoonRadius = 10;
    private const float BetweenMoons = 0.25f;
    private const float MoonSpeed = 12;
    private const int MoonsForEachSpeck = 10;
    private const float SpeckSize = 7;

    public static void Create(World world, in Pictures pictures)
    {
        var sunSprite = Sprite.Create(pictures.GetDisc(0)) with { Size = new Vector2(SunSize) };
        var sun = world.CreateEntity().Set(Transform2D.Identity).Set(sunSprite);
        var glowSprite = CreateGlow(pictures, SunGlowSize);
        _ = world.CreateEntity().Set(Transform2D.Identity with { Depth = SunGlowDepth }).Set(glowSprite).Add<ChildOf>(sun);

        for (var i = 0; i < PlanetCount; i++)
        {
            var radius = NearestPlanetRadius + (i * BetweenPlanets);
            var orbit = new Orbit
            {
                Radius = radius,
                Angle = (i * GoldenAngle) % MathF.Tau,
                RadiansPerSecond = PlanetSpeed / radius
            };
            var size = 10 + (i % 4 * 2);
            var sprite = Sprite.Create(pictures.GetDisc(1 + i)) with { Size = new Vector2(size) };
            var planet = world.CreateEntity().Set(Transform2D.Identity).Set(orbit).Set(sprite).Add<ChildOf>(sun);
            CreateMoons(world, pictures, planet);
        }
    }

    private static void CreateMoons(
        World world,
        in Pictures pictures,
        Entity planet)
    {
        for (var i = 0; i < MoonsPerPlanet; i++)
        {
            var radius = NearestMoonRadius + (i * BetweenMoons);
            var direction = i % 2 == 0 ? 1 : -1;
            var orbit = new Orbit
            {
                Radius = radius,
                Angle = (i * GoldenAngle) % MathF.Tau,
                RadiansPerSecond = direction * MoonSpeed / radius
            };
            var size = 2 + (i % 3);
            var isSpeck = i % MoonsForEachSpeck == 0;
            var sprite = isSpeck ? CreateGlow(pictures, SpeckSize) : Sprite.Create(pictures.GetDisc(i)) with { Size = new Vector2(size) };
            _ = world.CreateEntity().Set(Transform2D.Identity).Set(orbit).Set(sprite).Add<ChildOf>(planet);
        }
    }

    private static Sprite CreateGlow(in Pictures pictures, float size)
    {
        return Sprite.Create(pictures.Glow) with
        {
            Size = new Vector2(size),
            Blend = GpuBlend.Alpha
        };
    }
}
