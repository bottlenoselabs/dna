// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetPlantsTests : IDisposable
{
    public PlanetPlantsTests()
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
    [InlineData(25, 3, 0, 1)]
    [InlineData(25, 1, 0, 0.5f)]
    [InlineData(25, 0, 0, 0)]
    [InlineData(-5, 3, 0, 0)]
    [InlineData(6, 3, 0, 0.5f)]
    [InlineData(45, 3, 0, 0.5f)]
    [InlineData(25, 3, 1, 0)]
    public void PlantsNeedWarmthAndRain(
        float temperature,
        float rainPerDay,
        float ice,
        float cover)
    {
        Assert.Equal(cover, PlanetPlants.GetCoverThatCanGrow(temperature, rainPerDay, ice), 0.001f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 0.5f)]
    [InlineData(30, 0.75f)]
    [InlineData(-5, 0)]
    public void PlantsNeedCarbonDioxide(
        float carbonDioxide,
        float cover)
    {
        Assert.Equal(cover, PlanetPlants.GetCoverThatCarbonDioxideAllows(carbonDioxide), 0.001f);
    }

    [Fact]
    public void PlantsGrowOnLandWhereItsWarmAndWet()
    {
        var planet = Planet.Create(1);
        Assert.Equal(0, planet.FractionOfLandWithPlants);
        for (var day = 0; day < 120; day++)
        {
            var left = PlanetClimate.StepsPerDay;
            while (left > 0)
            {
                left -= planet.Step(left);
            }
        }

        var plants = planet.Plants.ToArray();
        var heights = planet.Heights.AsSpan().ToArray();
        var fractionOfLand = planet.FractionOfLandWithPlants;
        var wettest = Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => heights[cell] > 0).MaxBy(planet.GetRainPerDay);
        var plantsWhereItsWettest = plants[wettest];
        planet.Destroy();

        Assert.All(Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => heights[cell] == 0), cell => Assert.Equal(0, plants[cell]));
        Assert.InRange(fractionOfLand, 0.05f, 0.9f);
        Assert.True(plantsWhereItsWettest > 0.5f);
    }
}
