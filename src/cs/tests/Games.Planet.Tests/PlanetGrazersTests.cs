// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetGrazersTests : IDisposable
{
    private const int MostDaysBeforeArriving = 120;

    public PlanetGrazersTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        Assert.False(Entities.Initialize().IsError);
    }

    public void Dispose()
    {
        Entities.Shutdown();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void GrazersShareTheFoodOfTheirCell()
    {
        Assert.Equal(PlanetGrazers.AppetitePerDay, PlanetGrazers.GetFoodOfEach(100_000_000, 1));
        Assert.Equal(50_000, PlanetGrazers.GetFoodOfEach(100_000_000, 10));
        Assert.Equal(0, PlanetGrazers.GetFoodOfEach(0, 3));
    }

    [Theory]
    [InlineData(PlanetGrazers.CarbonWhenStarving - 1, 0, 15, 0.02f)]
    [InlineData(PlanetGrazers.CarbonOfAGrazer, PlanetGrazers.DaysToLive + 1, 15, 0.02f)]
    [InlineData(PlanetGrazers.CarbonOfAGrazer, 0, PlanetGrazers.ColdestToLive - 1, 0.02f)]
    [InlineData(PlanetGrazers.CarbonOfAGrazer, 0, PlanetGrazers.HottestToLive + 1, 0.02f)]
    [InlineData(PlanetGrazers.CarbonOfAGrazer, 0, 15, PlanetGrazers.LeastOxygen - 0.001f)]
    public void AGrazerDiesWhenItStarvesGrowsOldFreezesOverheatsOrRunsOutOfOxygen(
        int carbon,
        int days,
        float temperature,
        float fractionOfOxygen)
    {
        var grazer = new PlanetGrazer
        {
            Carbon = carbon,
            Days = days
        };

        Assert.Equal(PlanetFate.Dies, PlanetGrazers.GetFate(grazer, temperature, fractionOfOxygen));
    }

    [Fact]
    public void AWellFedGrazerHasYoung()
    {
        var wellFed = new PlanetGrazer { Carbon = PlanetGrazers.CarbonToHaveYoung };
        var fed = new PlanetGrazer { Carbon = PlanetGrazers.CarbonOfAGrazer };

        Assert.Equal(PlanetFate.HasYoung, PlanetGrazers.GetFate(wellFed, 15, 0.02f));
        Assert.Equal(PlanetFate.Lives, PlanetGrazers.GetFate(fed, 15, 0.02f));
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
        Assert.True(planet.FractionOfOxygen >= PlanetGrazers.OxygenToArrive - 0.001f, $"{planet.FractionOfOxygen} oxygen.");
        Assert.InRange(planet.GrazerCount, 1, PlanetGrazers.FirstCount);
        for (var day = 0; day < 60; day++)
        {
            StepADay(ref planet);
        }

        var places = GetPlaces(planet);
        var cells = places.Select(static place => PlanetGrid.GetCell(place.AsVector3())).ToArray();
        Assert.Equal(planet.GrazerCount, places.Length);
        Assert.True(planet.GrazerCount > 10 * PlanetGrazers.FirstCount, $"{planet.GrazerCount} grazers.");
        Assert.True(cells.Distinct().Count() > 5 * PlanetGrazers.FirstCount, $"{cells.Distinct().Count()} cells.");
        Assert.All(cells, cell => Assert.True(planet.Heights[cell] > 0));
        Assert.All(places, place => Assert.Equal(planet.Heights[PlanetGrid.GetCell(place.AsVector3())], place.W));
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

        var places = new Vector4[planet.GrazerCount];
        var count = planet.WriteGrazers(places, out var firstHungry);

        Assert.Equal(planet.GrazerCount, count);
        Assert.InRange(planet.HungryGrazerCount, 1, planet.GrazerCount - 1);
        Assert.Equal(count - planet.HungryGrazerCount, firstHungry);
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
    public void DestroyingAPlanetDestroysItsGrazers()
    {
        var planet = Planet.Create(1);
        while (!planet.HaveGrazersArrived)
        {
            StepADay(ref planet);
        }

        Assert.Equal(planet.GrazerCount, Entities.Count);
        planet.Destroy();

        Assert.Equal(0, Entities.Count);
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
        var places = new Vector4[planet.GrazerCount + 1];
        var count = planet.WriteGrazers(places, out _);
        return places[..count];
    }

    private static void StepADay(ref Planet planet)
    {
        var steps = PlanetClimate.StepsPerDay;
        while (steps > 0)
        {
            steps -= planet.Step(steps);
        }
    }
}
