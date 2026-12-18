// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class GrazersTests : IDisposable
{
    private const int MostDaysBeforeArriving = 120;

    public GrazersTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void GrazersShareTheFoodOfTheirCell()
    {
        Assert.Equal(Grazers.AppetitePerDay, Grazers.GetFoodOfEach(100_000_000, 1));
        Assert.Equal(50_000, Grazers.GetFoodOfEach(100_000_000, 10));
        Assert.Equal(0, Grazers.GetFoodOfEach(0, 3));
    }

    [Theory]
    [InlineData(Grazers.CarbonWhenStarving - 1, 0, 15, 0.02f)]
    [InlineData(Grazers.CarbonOfAGrazer, Grazers.DaysToLive + 1, 15, 0.02f)]
    [InlineData(Grazers.CarbonOfAGrazer, 0, Grazers.ColdestToLive - 1, 0.02f)]
    [InlineData(Grazers.CarbonOfAGrazer, 0, Grazers.HottestToLive + 1, 0.02f)]
    [InlineData(Grazers.CarbonOfAGrazer, 0, 15, Grazers.LeastOxygen - 0.001f)]
    public void AGrazerDiesWhenItStarvesGrowsOldFreezesOverheatsOrRunsOutOfOxygen(
        int carbon,
        int days,
        float temperature,
        float fractionOfOxygen)
    {
        var grazer = new Grazer
        {
            Carbon = carbon,
            Days = days
        };

        Assert.Equal(Fate.Dies, Grazers.GetFate(grazer, temperature, fractionOfOxygen));
    }

    [Fact]
    public void AWellFedGrazerHasYoung()
    {
        var wellFed = new Grazer { Carbon = Grazers.CarbonToHaveYoung };
        var fed = new Grazer { Carbon = Grazers.CarbonOfAGrazer };

        Assert.Equal(Fate.HasYoung, Grazers.GetFate(wellFed, 15, 0.02f));
        Assert.Equal(Fate.Lives, Grazers.GetFate(fed, 15, 0.02f));
    }

    [Fact]
    public void GrazersArriveOnceThereIsEnoughOxygenAndSpreadOverTheLand()
    {
        var planet = Planet.Create(1);
        var days = 0;
        while (!planet.HaveGrazersArrived && days < MostDaysBeforeArriving)
        {
            Assert.Equal(0, planet.GrazerCount);
            StepADay(ref planet);
            days++;
        }

        Assert.True(planet.HaveGrazersArrived);
        Assert.True(planet.FractionOfOxygen >= Grazers.OxygenToArrive - 0.001f, $"{planet.FractionOfOxygen} oxygen.");
        Assert.InRange(planet.GrazerCount, 1, Grazers.FirstCount);
        for (var day = 0; day < 60; day++)
        {
            StepADay(ref planet);
        }

        var places = GetPlaces(planet);
        var cells = places.Select(static place => Grid.GetCell(place.AsVector3())).ToArray();
        Assert.Equal(planet.GrazerCount, places.Length);
        Assert.True(planet.GrazerCount > 10 * Grazers.FirstCount, $"{planet.GrazerCount} grazers.");
        Assert.True(cells.Distinct().Count() > 5 * Grazers.FirstCount, $"{cells.Distinct().Count()} cells.");
        Assert.All(cells, cell => Assert.True(planet.Heights[cell] > 0));
        Assert.All(places, place => Assert.Equal(planet.Heights[Grid.GetCell(place.AsVector3())], place.W));
        planet.Destroy();
    }

    [Fact]
    public void SomeGrazersAreHungryAndAreDrawnAfterTheFedOnes()
    {
        var planet = Planet.Create(1);
        for (var day = 0; day < 150; day++)
        {
            StepADay(ref planet);
        }

        var places = new Vector4[planet.GrazerCount + planet.HunterCount];
        var count = planet.WriteAnimals(places, out var firstHungry, out var firstHunter);

        Assert.Equal(planet.GrazerCount + planet.HunterCount, count);
        Assert.InRange(planet.HungryGrazerCount, 1, planet.GrazerCount - 1);
        Assert.Equal(planet.GrazerCount - planet.HungryGrazerCount, firstHungry);
        Assert.Equal(planet.GrazerCount, firstHunter);
        planet.Destroy();
    }

    [Fact]
    public void TheWorkersGiveTheSameGrazersAsOneThread()
    {
        const int dayCount = 90;
        var withWorkers = Planet.Create(1);
        for (var day = 0; day < dayCount; day++)
        {
            StepADay(ref withWorkers);
        }

        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        var withOneThread = Planet.Create(1);
        for (var day = 0; day < dayCount; day++)
        {
            StepADay(ref withOneThread);
        }

        Assert.True(withWorkers.GrazerCount > 0);
        Assert.Equal(withWorkers.GrazerCount, withOneThread.GrazerCount);
        Assert.Equal(withWorkers.CarbonInGrazers, withOneThread.CarbonInGrazers);
        Assert.Equal(GetPlaces(withWorkers), GetPlaces(withOneThread));
        withOneThread.Destroy();
        withWorkers.Destroy();
    }

    [Fact]
    public void GrazersArriveInHerdsWhichTheirYoungJoinAndWhichSplitWhenTheyGrowLarge()
    {
        var planet = Planet.Create(1);
        while (!planet.HaveGrazersArrived)
        {
            StepADay(ref planet);
        }

        Assert.Equal(Grazers.HerdCount, planet.HerdCount);
        for (var day = 0; day < 60; day++)
        {
            StepADay(ref planet);
        }

        var world = planet.World;
        var grazerCount = planet.GrazerCount;
        var herdCount = planet.HerdCount;
        var inHerds = world.Query<Grazer>().With<ChildOf>().Count;
        var countedInHerds = 0;
        foreach (var table in world.Query<Herd>())
        {
            foreach (ref readonly var herd in table.GetSpan<Herd>())
            {
                countedInHerds += herd.Count;
            }
        }

        planet.Destroy();

        Assert.True(grazerCount > Grazers.FirstCount, $"{grazerCount} grazers.");
        Assert.InRange(herdCount, Grazers.HerdCount + 1, grazerCount);
        Assert.Equal(grazerCount, inHerds);
        Assert.Equal(grazerCount, countedInHerds);
    }

    [Fact]
    public void AHerdMigratesToLandWithPlantsAndNoGrazers()
    {
        var planet = Planet.Create(1);
        while (!planet.HaveGrazersArrived)
        {
            StepADay(ref planet);
        }

        var world = planet.World;
        foreach (var table in world.Query<Grazer>())
        {
            var entities = table.GetEntities();
            for (var row = entities.Length - 1; row >= 0; row--)
            {
                entities[row].Destroy();
            }
        }

        var days = 0;
        while (world.Query<Grazer>().Count == 0 && days <= Grazers.DaysBetweenMigrations)
        {
            StepADay(ref planet);
            days++;
        }

        var grazerCount = planet.GrazerCount;
        var herdCount = planet.HerdCount;
        planet.Destroy();

        Assert.Equal(Grazers.MigratingCount, grazerCount);
        Assert.Equal(1, herdCount);
    }

    [Fact]
    public void DestroyingAPlanetDestroysTheWorldOfItsGrazers()
    {
        var planet = Planet.Create(1);
        while (!planet.HaveGrazersArrived)
        {
            StepADay(ref planet);
        }

        var world = planet.World;
        Assert.Equal(planet.GrazerCount + planet.HunterCount + world.Query<Herd>().Count, world.Count);
        planet.Destroy();

        Assert.False(world.IsAlive);
    }

    [Fact]
    public void ADayOfGrazersMakesNoGarbage()
    {
        var planet = Planet.Create(1);
        while (planet.GrazerCount < 1000)
        {
            StepADay(ref planet);
        }

        StepADay(ref planet);
        var before = GC.GetAllocatedBytesForCurrentThread();
        StepADay(ref planet);
        var garbage = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, garbage);
        planet.Destroy();
    }

    private static Vector4[] GetPlaces(in Planet planet)
    {
        var places = new Vector4[planet.GrazerCount + planet.HunterCount + 1];
        _ = planet.WriteAnimals(places, out _, out var firstHunter);
        return places[..firstHunter];
    }

    private static void StepADay(ref Planet planet)
    {
        var steps = Climate.StepsPerDay;
        while (steps > 0)
        {
            steps -= planet.Step(steps);
        }
    }
}
