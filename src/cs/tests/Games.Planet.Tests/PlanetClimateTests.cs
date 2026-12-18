// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetClimateTests : IDisposable
{
    private readonly ArrayFixed<float> _heights;
    private readonly PlanetCells _cells;
    private readonly ArrayFixed<float> _plants;
    private readonly ArrayFixed<float> _moisture;
    private readonly ArrayFixed<float> _clouds;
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
        _moisture = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = _moisture.Add(PlanetAir.GetFirstMoisture(_climate.GetTemperature(cell)));
        }

        _clouds = CreateClouds(_moisture);
    }

    public void Dispose()
    {
        _climate.Destroy();
        _clouds.Destroy();
        _moisture.Destroy();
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
    public void MoreCarbonDioxideWarmsThePlanet()
    {
        var withMore = new PlanetClimate(_heights, _cells, _plants);
        withMore.SetCarbonDioxide(4 * PlanetAir.FirstCarbonDioxide);
        Step(ref _climate, _moisture, _clouds, PlanetClimate.StepsPerDay * 60);
        Step(ref withMore, _moisture, _clouds, PlanetClimate.StepsPerDay * 60);
        var averageWithFirst = GetAverageTemperature(_climate, -1, 1);
        var averageWithMore = GetAverageTemperature(withMore, -1, 1);
        withMore.Destroy();

        Assert.True(averageWithMore > averageWithFirst + 0.5f);
    }

    [Fact]
    public void DryAirLetsMoreHeatOut()
    {
        var dry = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = dry.Add(_moisture[cell] / 4);
        }

        var withDryAir = new PlanetClimate(_heights, _cells, _plants);
        Step(ref _climate, _moisture, _clouds, PlanetClimate.StepsPerDay * 30);
        Step(ref withDryAir, dry, _clouds, PlanetClimate.StepsPerDay * 30);
        var averageWithWetAir = GetAverageTemperature(_climate, -1, 1);
        var averageWithDryAir = GetAverageTemperature(withDryAir, -1, 1);
        withDryAir.Destroy();
        dry.Destroy();

        Assert.True(averageWithDryAir < averageWithWetAir - 1);
    }

    [Fact]
    public void TheAirIsColderHigherUp()
    {
        Step(PlanetClimate.StepsPerDay * 30);

        var surface = GetAverageTemperature(-1, 1);
        var lower = Enumerable.Range(0, PlanetGrid.CellCount).Average(cell => _climate.GetLayerTemperatures(cell).Lower);
        var upper = Enumerable.Range(0, PlanetGrid.CellCount).Average(cell => _climate.GetLayerTemperatures(cell).Upper);
        Assert.True(lower < surface);
        Assert.True(upper < lower);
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

    [Fact]
    public void CloudsCoolThePlanetByDayAndWarmItByNight()
    {
        var overcast = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        var clear = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = overcast.Add(1);
            _ = clear.Add(0);
        }

        var underClouds = new PlanetClimate(_heights, _cells, _plants);
        var underClearSky = new PlanetClimate(_heights, _cells, _plants);
        var nightSide = Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => Vector3.Dot(PlanetGrid.GetCenter(cell), underClouds.GetSunDirection(0)) < -0.5f).ToArray();
        var nightLossUnderClouds = GetNightLoss(ref underClouds, _moisture, overcast, nightSide);
        var nightLossUnderClearSky = GetNightLoss(ref underClearSky, _moisture, clear, nightSide);
        Step(ref underClouds, _moisture, overcast, PlanetClimate.StepsPerDay * 30);
        Step(ref underClearSky, _moisture, clear, PlanetClimate.StepsPerDay * 30);
        var averageUnderClouds = GetAverageTemperature(underClouds, -1, 1);
        var averageUnderClearSky = GetAverageTemperature(underClearSky, -1, 1);
        underClouds.Destroy();
        underClearSky.Destroy();
        overcast.Destroy();
        clear.Destroy();

        Assert.True(averageUnderClouds < averageUnderClearSky - 1);
        Assert.True(nightLossUnderClouds < nightLossUnderClearSky);
    }

    private static float GetNightLoss(
        ref PlanetClimate climate,
        ArrayFixed<float> moisture,
        ArrayFixed<float> clouds,
        int[] cells)
    {
        var copy = climate;
        var before = cells.Average(cell => copy.GetTemperature(cell));
        Step(ref climate, moisture, clouds, 1);
        copy = climate;
        return before - cells.Average(cell => copy.GetTemperature(cell));
    }

    private ArrayFixed<float> CreateClouds(ArrayFixed<float> moisture)
    {
        var clouds = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = clouds.Add(PlanetClouds.GetCover(moisture[cell], PlanetAir.GetCapacity(_climate.GetTemperature(cell))));
        }

        return clouds;
    }

    private void Step(int count)
    {
        Step(ref _climate, _moisture, _clouds, count);
    }

    private static void Step(
        ref PlanetClimate climate,
        ArrayFixed<float> moisture,
        ArrayFixed<float> clouds,
        int count)
    {
        while (count > 0)
        {
            var runCount = Math.Min(count, climate.StepsLeftInDay);
            var job = default(Job);
            for (var step = 0; step < runCount; step++)
            {
                job = climate.ScheduleStep(step, moisture, clouds, job);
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
