// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetClimateTests : IDisposable
{
    private readonly ArrayFixed<float> _heights;
    private PlanetClimate _climate;

    public PlanetClimateTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        _heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(_heights, 1);
        _climate = new PlanetClimate(_heights);
    }

    public void Dispose()
    {
        _climate.Destroy();
        _heights.Destroy();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void TheAveragesGiveEachCellItsShareOfTheArea()
    {
        var totalArea = Enumerable.Range(0, PlanetGrid.CellCount).Sum(static cell => (double)PlanetGrid.GetArea(cell));
        var temperature = Enumerable.Range(0, PlanetGrid.CellCount).Sum(cell => PlanetGrid.GetArea(cell) * _climate.GetTemperature(cell)) / totalArea;
        var ice = Enumerable.Range(0, PlanetGrid.CellCount).Sum(cell => PlanetGrid.GetArea(cell) * _climate.Ice[cell]) / totalArea;

        Assert.Equal(temperature, _climate.AverageTemperature, 0.01);
        Assert.Equal(ice, _climate.FractionOfIce, 0.001);
    }

    [Fact]
    public void TheAveragesChangeOnceADay()
    {
        var first = _climate.AverageTemperature;

        Step(PlanetClimate.StepsPerDay - 1);
        Assert.Equal(first, _climate.AverageTemperature);

        Step(1);
        Assert.NotEqual(first, _climate.AverageTemperature);
        Assert.Equal(PlanetClimate.StepsPerDay, _climate.StepCount);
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
            _climate.Step();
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
    public void TheWorkersGiveTheSameClimateAsOneThread()
    {
        Step(PlanetClimate.StepsPerDay);
        var temperatures = Enumerable.Range(0, PlanetGrid.CellCount).Select(_climate.GetTemperature).ToArray();
        var ice = _climate.Ice.ToArray();
        var iceOfDay = _climate.IceOfDay.ToArray();
        var averageTemperature = _climate.AverageTemperature;
        _climate.Destroy();
        Jobs.Shutdown();
        Assert.False(Jobs.Initialize(0).IsError);
        _climate = new PlanetClimate(_heights);

        Step(PlanetClimate.StepsPerDay);

        Assert.Equal(temperatures, Enumerable.Range(0, PlanetGrid.CellCount).Select(_climate.GetTemperature));
        Assert.Equal(ice, _climate.Ice.ToArray());
        Assert.Equal(iceOfDay, _climate.IceOfDay.ToArray());
        Assert.Equal(averageTemperature, _climate.AverageTemperature);
    }

    [Fact]
    public void StepsInARunStopAtTheEndOfTheDay()
    {
        Step(PlanetClimate.StepsPerDay - 3);
        var first = _climate.AverageTemperature;

        Assert.Equal(3, _climate.Step(10));
        Assert.NotEqual(first, _climate.AverageTemperature);
        Assert.Equal(PlanetClimate.StepsPerDay, _climate.StepCount);
        Assert.Equal(PlanetClimate.StepsPerDay, _climate.Step(PlanetClimate.StepsPerDay * 2));
        Assert.Equal(2 * PlanetClimate.StepsPerDay, _climate.StepCount);
    }

    [Fact]
    public void StepsInARunGiveTheSameClimateAsOneAtATime()
    {
        Step(PlanetClimate.StepsPerDay + 7);
        var temperatures = Enumerable.Range(0, PlanetGrid.CellCount).Select(_climate.GetTemperature).ToArray();
        var ice = _climate.Ice.ToArray();
        var iceOfDay = _climate.IceOfDay.ToArray();
        var averageTemperature = _climate.AverageTemperature;
        _climate.Destroy();
        _climate = new PlanetClimate(_heights);

        var stepCount = PlanetClimate.StepsPerDay + 7;
        while (stepCount > 0)
        {
            stepCount -= _climate.Step(Math.Min(stepCount, 5));
        }

        Assert.Equal(temperatures, Enumerable.Range(0, PlanetGrid.CellCount).Select(_climate.GetTemperature));
        Assert.Equal(ice, _climate.Ice.ToArray());
        Assert.Equal(iceOfDay, _climate.IceOfDay.ToArray());
        Assert.Equal(averageTemperature, _climate.AverageTemperature);
    }

    private void Step(int count)
    {
        for (var step = 0; step < count; step++)
        {
            _climate.Step();
        }
    }

    private float GetAverageTemperature(float lowestY, float highestY)
    {
        return GetCells(lowestY, highestY).Average(cell => _climate.GetTemperature(cell));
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
