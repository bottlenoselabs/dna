// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
[CollectionDefinition(nameof(Planet), DisableParallelization = true)]
public sealed class PlanetTests : IDisposable
{
    public PlanetTests()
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

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(uint.MaxValue)]
    public void APlanetHasLandAndMoreSea(uint seed)
    {
        var planet = Planet.Create(seed);

        var heights = planet.Heights.AsSpan().ToArray();

        Assert.Equal(PlanetGrid.CellCount, heights.Length);
        Assert.Equal(0, heights.Min());
        Assert.Equal(1, heights.Max());
        Assert.InRange(heights.Count(static height => height == 0) / (float)heights.Length, 0.61f, 0.63f);
        planet.Destroy();
    }

    [Fact]
    public void TheSameSeedMakesTheSamePlanet()
    {
        var first = Planet.Create(5);
        var same = Planet.Create(5);
        var other = Planet.Create(6);

        Assert.True(first.Heights.AsSpan().SequenceEqual(same.Heights.AsSpan()));
        Assert.False(first.Heights.AsSpan().SequenceEqual(other.Heights.AsSpan()));
        first.Destroy();
        same.Destroy();
        other.Destroy();
    }

    [Fact]
    public void TheAveragesGiveEachCellItsShareOfTheArea()
    {
        var planet = Planet.Create(1);
        AssertAveragesOfCells(planet);
        Step(ref planet, PlanetClimate.StepsPerDay * 3);
        AssertAveragesOfCells(planet);
        planet.Destroy();
    }

    [Fact]
    public void TheAveragesChangeOnceADay()
    {
        var planet = Planet.Create(1);
        var first = planet.AverageTemperature;

        Step(ref planet, PlanetClimate.StepsPerDay - 1);
        Assert.Equal(first, planet.AverageTemperature);

        Step(ref planet, 1);
        Assert.NotEqual(first, planet.AverageTemperature);
        Assert.Equal(PlanetClimate.StepsPerDay, planet.StepCount);
        planet.Destroy();
    }

    [Fact]
    public void StepsInARunStopAtTheEndOfTheDay()
    {
        var planet = Planet.Create(1);
        Step(ref planet, PlanetClimate.StepsPerDay - 3);
        var first = planet.AverageTemperature;

        Assert.Equal(3, planet.Step(10));
        Assert.NotEqual(first, planet.AverageTemperature);
        Assert.Equal(PlanetClimate.StepsPerDay, planet.StepCount);
        Assert.Equal(PlanetClimate.StepsPerDay, planet.Step(PlanetClimate.StepsPerDay * 2));
        Assert.Equal(2 * PlanetClimate.StepsPerDay, planet.StepCount);
        planet.Destroy();
    }

    [Fact]
    public void StepsInARunGiveTheSamePlanetAsOneAtATime()
    {
        const int stepCount = (PlanetClimate.StepsPerDay * 3) + 7;
        var oneAtATime = Planet.Create(1);
        Step(ref oneAtATime, stepCount);
        var inRuns = Planet.Create(1);
        var left = stepCount;
        while (left > 0)
        {
            left -= inRuns.Step(Math.Min(left, 5));
        }

        AssertSame(oneAtATime, inRuns);
        oneAtATime.Destroy();
        inRuns.Destroy();
    }

    [Fact]
    public void TheWorkersGiveTheSamePlanetAsOneThread()
    {
        const int stepCount = PlanetClimate.StepsPerDay * 3;
        var withWorkers = Planet.Create(1);
        Step(ref withWorkers, stepCount);
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        var withOneThread = Planet.Create(1);
        Step(ref withOneThread, stepCount);

        AssertSame(withWorkers, withOneThread);
        withWorkers.Destroy();
        withOneThread.Destroy();
    }

    private static void Step(
        ref Planet planet,
        int count)
    {
        for (var step = 0; step < count; step++)
        {
            planet.Step();
        }
    }

    private static void AssertSame(
        in Planet expected,
        in Planet actual)
    {
        var expectedPlanet = expected;
        var actualPlanet = actual;
        Assert.Equal(Enumerable.Range(0, PlanetGrid.CellCount).Select(expectedPlanet.GetTemperature), Enumerable.Range(0, PlanetGrid.CellCount).Select(actualPlanet.GetTemperature));
        Assert.Equal(Enumerable.Range(0, PlanetGrid.CellCount).Select(expectedPlanet.GetRainPerDay), Enumerable.Range(0, PlanetGrid.CellCount).Select(actualPlanet.GetRainPerDay));
        Assert.Equal(expected.Ice.ToArray(), actual.Ice.ToArray());
        Assert.Equal(expected.IceOfDay.ToArray(), actual.IceOfDay.ToArray());
        Assert.Equal(expected.Plants.ToArray(), actual.Plants.ToArray());
        Assert.Equal(expected.AverageTemperature, actual.AverageTemperature);
        Assert.Equal(expected.AverageRainPerDay, actual.AverageRainPerDay);
        Assert.Equal(expected.FractionOfLandWithPlants, actual.FractionOfLandWithPlants);
        Assert.Equal(expected.CarbonOfCells.ToArray(), actual.CarbonOfCells.ToArray());
        Assert.Equal(expected.CarbonInAir, actual.CarbonInAir);
        Assert.Equal(expected.GrazerCount, actual.GrazerCount);
        Assert.Equal(expected.CarbonInGrazers, actual.CarbonInGrazers);
    }

    private static void AssertAveragesOfCells(in Planet planet)
    {
        var copy = planet;
        var ice = planet.Ice.ToArray();
        var plants = planet.Plants.ToArray();
        var heights = planet.Heights.AsSpan().ToArray();
        var totalArea = Enumerable.Range(0, PlanetGrid.CellCount).Sum(static cell => (double)PlanetGrid.GetArea(cell));
        var land = Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => heights[cell] > 0).ToArray();
        var landArea = land.Sum(static cell => (double)PlanetGrid.GetArea(cell));
        var temperature = Enumerable.Range(0, PlanetGrid.CellCount).Sum(cell => PlanetGrid.GetArea(cell) * copy.GetTemperature(cell)) / totalArea;
        var fractionOfIce = Enumerable.Range(0, PlanetGrid.CellCount).Sum(cell => PlanetGrid.GetArea(cell) * ice[cell]) / totalArea;
        var rain = Enumerable.Range(0, PlanetGrid.CellCount).Sum(cell => PlanetGrid.GetArea(cell) * copy.GetRainPerDay(cell)) / totalArea;
        var fractionOfLandWithPlants = land.Sum(cell => PlanetGrid.GetArea(cell) * plants[cell]) / landArea;

        Assert.Equal(temperature, planet.AverageTemperature, 0.01);
        Assert.Equal(fractionOfIce, planet.FractionOfIce, 0.001);
        Assert.Equal(rain, planet.AverageRainPerDay, 0.001);
        Assert.Equal(fractionOfLandWithPlants, planet.FractionOfLandWithPlants, 0.001);
    }
}
