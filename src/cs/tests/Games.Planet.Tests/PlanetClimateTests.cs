// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetClimateTests : IDisposable
{
    private readonly ArrayFixed<float> _heights;
    private readonly PlanetCells _cells;
    private readonly ArrayFixed<float> _plants;
    private PlanetClimate _climate;

    public PlanetClimateTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        _heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(_heights, 1);
        _cells = PlanetCells.Create();
        _plants = PlanetPlants.CreateCover();
        _climate = new PlanetClimate(_heights, _cells, _plants);
    }

    public void Dispose()
    {
        _climate.Destroy();
        _plants.Destroy();
        _cells.Destroy();
        _heights.Destroy();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void SpreadingHeatNeitherMakesNorLosesAny()
    {
        Step(100);

        var sum = 0.0;
        var moved = 0.0;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var watts = _climate.GetWattsFromNeighbors(cell);
            sum += watts;
            moved += Math.Abs(watts);
        }

        Assert.True(moved > PlanetGrid.CellCount);
        Assert.InRange(sum / moved, -1e-4, 1e-4);
    }

    [Fact]
    public void AYearHasOppositeSeasonsAndEndsWhereItStarted()
    {
        const int quarter = PlanetClimate.StepsPerYear / 4;
        var firstAverage = GetAverageTemperature(-1, 1);

        Step(quarter + (quarter / 2));
        var northInSummer = GetAverageTemperature(0.5f, 1);
        var southInWinter = GetAverageTemperature(-1, -0.5f);
        var iceInNorthInSummer = GetAverageIce(0.5f, 1);

        Step(2 * quarter);
        var northInWinter = GetAverageTemperature(0.5f, 1);
        var southInSummer = GetAverageTemperature(-1, -0.5f);
        var iceInNorthInWinter = GetAverageIce(0.5f, 1);

        Step(quarter / 2);
        var lastAverage = GetAverageTemperature(-1, 1);

        Assert.True(northInSummer > northInWinter + 10);
        Assert.True(southInSummer > southInWinter + 10);
        Assert.True(iceInNorthInWinter > iceInNorthInSummer + 0.1f);
        Assert.InRange(lastAverage, 14, 19);
        Assert.InRange(lastAverage - firstAverage, -1, 1);
    }

    [Fact]
    public void LandWarmsAndCoolsMoreThanSeaInADay()
    {
        var cells = GetCells(-0.2f, 0.2f).ToArray();
        var coldest = cells.Select(cell => _climate.GetTemperature(cell)).ToArray();
        var warmest = coldest.ToArray();
        for (var step = 0; step < PlanetClimate.StepsPerDay; step++)
        {
            Step(1);
            for (var index = 0; index < cells.Length; index++)
            {
                var temperature = _climate.GetTemperature(cells[index]);
                coldest[index] = Math.Min(coldest[index], temperature);
                warmest[index] = Math.Max(warmest[index], temperature);
            }
        }

        var land = cells.Select((cell, index) => (cell, index)).Where(pair => _heights[pair.cell] > 0).Average(pair => warmest[pair.index] - coldest[pair.index]);
        var sea = cells.Select((cell, index) => (cell, index)).Where(pair => _heights[pair.cell] == 0).Average(pair => warmest[pair.index] - coldest[pair.index]);
        Assert.True(land > 2 * sea);
        Assert.True(land > 0.5f);
    }

    [Fact]
    public void MoreCarbonDioxideKeepsMoreHeatIn()
    {
        var withFirst = PlanetClimate.GetGreenhouseEffect(PlanetAir.FirstCarbonDioxide);
        var withDouble = PlanetClimate.GetGreenhouseEffect(2 * PlanetAir.FirstCarbonDioxide);
        var withHalf = PlanetClimate.GetGreenhouseEffect(PlanetAir.FirstCarbonDioxide / 2);
        var withNone = PlanetClimate.GetGreenhouseEffect(0);

        Assert.Equal(0.7f, withFirst, 0.0001f);
        Assert.Equal(withDouble - withFirst, withFirst - withHalf, 0.0001f);
        Assert.True(withDouble > withFirst);
        Assert.True(withNone < withHalf);
        Assert.True(PlanetClimate.GetWattsToSpace(15, withDouble) < PlanetClimate.GetWattsToSpace(15, withFirst));
    }

    [Fact]
    public void MoreCarbonDioxideWarmsThePlanet()
    {
        var withMore = new PlanetClimate(_heights, _cells, _plants);
        withMore.SetCarbonDioxide(4 * PlanetAir.FirstCarbonDioxide);
        Step(ref _climate, PlanetClimate.StepsPerDay * 60);
        Step(ref withMore, PlanetClimate.StepsPerDay * 60);
        var averageWithFirst = GetAverageTemperature(_climate, -1, 1);
        var averageWithMore = GetAverageTemperature(withMore, -1, 1);
        withMore.Destroy();

        Assert.True(averageWithMore > averageWithFirst + 0.5f);
    }

    [Fact]
    public void PlantsMakeTheLandReflectLessSunlight()
    {
        var land = Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => _heights[cell] > 0 && Math.Abs(PlanetGrid.GetCenter(cell).Y) < 0.3f).ToArray();
        _plants.AsSpan().Fill(1);
        Step(PlanetClimate.StepsPerDay);
        var withPlants = land.Average(cell => _climate.GetTemperature(cell));
        _plants.AsSpan().Clear();
        Step(PlanetClimate.StepsPerDay);
        var withoutPlants = land.Average(cell => _climate.GetTemperature(cell));

        Assert.True(withPlants > withoutPlants);
    }

    private void Step(int count)
    {
        Step(ref _climate, count);
    }

    private static void Step(
        ref PlanetClimate climate,
        int count)
    {
        while (count > 0)
        {
            var runCount = Math.Min(count, climate.StepsLeftInDay);
            var job = default(Job);
            for (var step = 0; step < runCount; step++)
            {
                job = climate.ScheduleStep(step, job);
            }

            job.Wait();
            climate.EndRun(runCount);
            count -= runCount;
        }
    }

    private float GetAverageTemperature(float lowestY, float highestY)
    {
        return GetAverageTemperature(_climate, lowestY, highestY);
    }

    private static float GetAverageTemperature(
        in PlanetClimate climate,
        float lowestY,
        float highestY)
    {
        var copy = climate;
        return GetCells(lowestY, highestY).Average(cell => copy.GetTemperature(cell));
    }

    private float GetAverageIce(float lowestY, float highestY)
    {
        return GetCells(lowestY, highestY).Average(cell => _climate.Ice[cell]);
    }

    private static IEnumerable<int> GetCells(float lowestY, float highestY)
    {
        return Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => PlanetGrid.GetCenter(cell).Y >= lowestY && PlanetGrid.GetCenter(cell).Y <= highestY);
    }
}
