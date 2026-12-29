// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

public static class SolarSystemFunctions
{
    private const int LeastPlanets = 5;
    private const int MostPlanets = 8;
    private const int FirstPlaceOfHome = 1;
    private const int LastPlaceOfHome = 3;
    private const float FromSunToFirstPlanet = 10;
    private const float HomeMoonDistance = 8;
    private const float HomeMoonRadius = 0.27f;
    private const int LeastDaysPerMoonTurn = 25;
    private const int MostDaysPerMoonTurn = 90;
    private const float MostPattern = 32;

    internal static void Create(World world, uint seed)
    {
        var solarSystem = new SolarSystem { Seed = seed };
        world.Set(solarSystem);
        CreateBodies(world, seed);
        var orbiting = new Orbiting(world);
        var step = world.Get<Climate>().StepCount;
        orbiting.MoveTo(step);
        orbiting.MoveTo(step + 1);
    }

    public static void Replace([EndsRef] World world)
    {
        var sunAndPlanets = world.Query<Body>().Without<ChildOf>();
        while (TryGetFirst(sunAndPlanets, out var body))
        {
            body.Destroy();
        }

        Create(world, world.Get<SolarSystem>().Seed + 1);
    }

    public static Vector3 GetHomePosition(World world, float fractionOfStep)
    {
        return TryGetFirst(world.Query<Home, SpacePosition>(), out var home) ? home.Get<SpacePosition>().GetAt(fractionOfStep) : default;
    }

    private static bool TryGetFirst(EntityQuery query, out Entity entity)
    {
        foreach (var table in query)
        {
            entity = table.GetEntities()[0];
            return true;
        }

        entity = default;
        return false;
    }

    private static void CreateBodies(World world, uint seed)
    {
        var random = RandomGenerator.Create(seed);
        var sun = CreateSun(ref random);
        _ = world.CreateEntity().Set(sun).Set(default(SpacePosition));

        var planetCount = random.GetCount(LeastPlanets, MostPlanets);
        var placeOfHome = random.GetCount(FirstPlaceOfHome, LastPlaceOfHome);
        var home = new Body
        {
            Kind = BodyKind.Rock,
            Radius = 1
        };
        var radiusOfHomeOrbit = 0f;
        var end = sun.Radius + FromSunToFirstPlanet;
        for (var place = 0; place < planetCount; place++)
        {
            var isHome = place == placeOfHome;
            var body = isHome ? home : CreatePlanet(ref random, (float)place / planetCount);
            var planet = world.CreateEntity().Set(body).Set(default(SpacePosition));
            var reach = CreateMoons(
                world,
                planet,
                body,
                isHome,
                ref random);
            var orbit = new Orbit
            {
                Radius = end + reach,
                FirstAngle = isHome ? MathF.PI : random.GetBetween(0, MathF.Tau)
            };
            _ = planet.Set(orbit);
            end = orbit.Radius + reach + random.GetBetween(3, 7);
            if (isHome)
            {
                _ = planet.Add<Home>();
                radiusOfHomeOrbit = orbit.Radius;
            }
        }

        SetYears(world, radiusOfHomeOrbit);
    }

    private static Body CreateSun(ref RandomGenerator random)
    {
        var red = new Vector3(1, 0.32f, 0.1f);
        var yellow = new Vector3(1, 0.75f, 0.35f);
        var blue = new Vector3(0.6f, 0.78f, 1);
        var warmth = random.GetBetween(-1, 1);
        var color = warmth < 0 ? Vector3.Lerp(yellow, blue, -warmth) : Vector3.Lerp(yellow, red, warmth);
        return new Body
        {
            Kind = BodyKind.Sun,
            Radius = random.GetBetween(6, 9),
            Color = color,
            SecondColor = Vector3.Lerp(color, Vector3.One, 0.5f),
            Pattern = random.GetBetween(0, MostPattern)
        };
    }

    private static Body CreatePlanet(ref RandomGenerator random, float fractionFromSun)
    {
        var isNear = fractionFromSun < random.GetBetween(0.3f, 0.6f);
        if (isNear)
        {
            return CreateRock(ref random, random.GetBetween(0.5f, 1.4f));
        }

        var isGas = random.GetFraction() < 0.6f;
        return isGas ? CreateGas(ref random) : CreateIce(ref random);
    }

    private static Body CreateRock(ref RandomGenerator random, float radius)
    {
        var rust = new Vector3(0.45f, 0.14f, 0.06f);
        var sand = new Vector3(0.55f, 0.42f, 0.22f);
        var gray = new Vector3(0.28f, 0.27f, 0.26f);
        var color = Vector3.Lerp(Vector3.Lerp(rust, sand, random.GetFraction()), gray, random.GetFraction());
        return new Body
        {
            Kind = BodyKind.Rock,
            Radius = radius,
            Color = color,
            SecondColor = color * random.GetBetween(0.35f, 0.6f),
            Pattern = random.GetBetween(0, MostPattern)
        };
    }

    private static Body CreateIce(ref RandomGenerator random)
    {
        var teal = new Vector3(0.12f, 0.45f, 0.5f);
        var blue = new Vector3(0.08f, 0.2f, 0.6f);
        return new Body
        {
            Kind = BodyKind.Ice,
            Radius = random.GetBetween(1.2f, 2.2f),
            Color = Vector3.Lerp(teal, blue, random.GetFraction()),
            SecondColor = new Vector3(0.75f, 0.85f, 0.95f),
            Pattern = random.GetBetween(0, MostPattern)
        };
    }

    private static Body CreateGas(ref RandomGenerator random)
    {
        var orange = new Vector3(0.6f, 0.3f, 0.12f);
        var cream = new Vector3(0.75f, 0.62f, 0.4f);
        var violet = new Vector3(0.3f, 0.18f, 0.5f);
        var color = Vector3.Lerp(Vector3.Lerp(orange, cream, random.GetFraction()), violet, random.GetFraction());
        return new Body
        {
            Kind = BodyKind.Gas,
            Radius = random.GetBetween(2.2f, 4),
            Color = color,
            SecondColor = Vector3.Lerp(color, Vector3.One, random.GetBetween(0.3f, 0.6f)),
            Pattern = random.GetBetween(0, MostPattern)
        };
    }

    private static float CreateMoons(
        World world,
        Entity planet,
        in Body body,
        bool isHome,
        ref RandomGenerator random)
    {
        var moonCount = body.Kind switch
        {
            BodyKind.Gas => random.GetCount(1, 4),
            BodyKind.Ice => random.GetCount(0, 2),
            _ => isHome ? 1 : random.GetCount(0, 1)
        };
        var reach = body.Radius;
        for (var i = 0; i < moonCount; i++)
        {
            var radius = isHome ? HomeMoonRadius : random.GetBetween(0.15f, 0.4f);
            var distance = isHome ? HomeMoonDistance : reach + random.GetBetween(0.9f, 1.6f);
            var orbit = new Orbit
            {
                Radius = distance,
                FirstAngle = random.GetBetween(0, MathF.Tau),
                StepsPerTurn = random.GetCount(LeastDaysPerMoonTurn, MostDaysPerMoonTurn) * Climate.StepsPerDay
            };
            _ = world.CreateEntity()
                .Set(CreateRock(ref random, radius))
                .Set(default(SpacePosition))
                .Set(orbit)
                .Add<ChildOf>(planet);
            reach = distance + radius;
        }

        return reach;
    }

    private static void SetYears(World world, float radiusOfHomeOrbit)
    {
        var planetTables = world.Query<Orbit>().Without<ChildOf>();
        foreach (var table in planetTables)
        {
            foreach (ref var orbit in table.GetSpan<Orbit>())
            {
                var yearsPerTurn = Maths.Pow(orbit.Radius / radiusOfHomeOrbit, 1.5f);
                orbit.StepsPerTurn = (int)MathF.Round(yearsPerTurn * Climate.StepsPerYear);
            }
        }
    }
}
