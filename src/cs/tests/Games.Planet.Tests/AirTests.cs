// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class AirTests : IDisposable
{
    private readonly ArrayFixed<float> _heights;
    private readonly Cells _cells;
    private readonly Air _air;

    public AirTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        _heights = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount);
        Terrain.Fill(_heights, 1);
        _cells = Cells.Create();
        _air = new Air(_heights, _cells);
    }

    public void Dispose()
    {
        _air.Destroy();
        _cells.Destroy();
        _heights.Destroy();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void WarmAirHoldsMoreWater()
    {
        Assert.Equal(25, Air.GetCapacity(15), 0.01);
        Assert.True(Air.GetCapacity(30) > 2 * Air.GetCapacity(15));
        Assert.True(Air.GetCapacity(0) < Air.GetCapacity(15) / 2);
        Assert.True(Air.GetCapacity(-60) > 0);
    }

    [Fact]
    public void TradeWindsBlowWestAndWesterliesBlowEast()
    {
        var equator = Grid.GetCell(Vector3.Normalize(new Vector3(1, 0.05f, 0)));
        var middleNorth = Grid.GetCell(Vector3.Normalize(new Vector3(1, 1, 0)));
        var middleSouth = Grid.GetCell(Vector3.Normalize(new Vector3(1, -1, 0)));
        var east = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Vector3.UnitX));

        Assert.True(Vector3.Dot(_air.Winds[equator], east) < -0.9f);
        Assert.True(Vector3.Dot(_air.Winds[middleNorth], east) > 0.5f);
        Assert.True(Vector3.Dot(_air.Winds[middleSouth], east) > 0.5f);
    }

    [Fact]
    public void WindBlowsIntoWhereItsWarmerThanTheRestOfItsLatitude()
    {
        var warmSpot = Vector3.Normalize(new Vector3(1, 0.7f, 0.3f));
        var temperatures = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var isWarm = Vector3.Dot(Grid.GetCenter(cell), warmSpot) > 0.97f;
            _ = temperatures.Add(isWarm ? 25 : 15);
        }

        _air.UpdateWind(temperatures, Vector3.UnitX);
        var air = _air;
        var aroundTheSpot = Enumerable.Range(0, Grid.CellCount).Where(cell => Vector3.Dot(Grid.GetCenter(cell), warmSpot) is > 0.96f and < 0.98f).ToArray();
        var inward = aroundTheSpot.Average(cell => Vector3.Dot(air.Winds[cell] - GetCirculation(cell), Vector3.Normalize(warmSpot - Grid.GetCenter(cell))));
        temperatures.Destroy();

        Assert.True(inward > 0.3f, $"{inward} m/s inward.");
    }

    [Fact]
    public void TheWindChangesWithTheSeasons()
    {
        var temperatures = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = temperatures.Add(15);
        }

        var nearTheEquator = Grid.GetCell(Vector3.Normalize(new Vector3(1, 0.05f, 0)));
        _air.UpdateWind(temperatures, Sun.GetDirection(Climate.DaysPerYear / 4));
        var inNorthernSummer = _air.Winds[nearTheEquator].Y;
        _air.UpdateWind(temperatures, Sun.GetDirection(Climate.DaysPerYear * 3 / 4));
        var inNorthernWinter = _air.Winds[nearTheEquator].Y;
        temperatures.Destroy();

        Assert.True(inNorthernSummer > 0);
        Assert.True(inNorthernWinter < 0);
    }

    [Fact]
    public void WindNeitherMakesNorLosesWater()
    {
        var sum = 0.0;
        var moved = 0.0;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var moistureMoved = _air.GetMoistureMovedByWind(cell);
            sum += moistureMoved;
            moved += Math.Abs(moistureMoved);
        }

        Assert.True(moved > 0);
        Assert.True(Math.Abs(sum) < moved * 1e-4);
    }

    [Fact]
    public void ItRainsMoreAtTheEquatorThanWhereTheAirSinks()
    {
        var planet = Planet.Create(1);
        for (var day = 0; day < 90; day++)
        {
            var left = Climate.StepsPerDay;
            while (left > 0)
            {
                left -= planet.Step(left);
            }
        }

        var atTheEquator = GetCells(-0.1f, 0.1f).Average(cell => planet.GetRainPerDay(cell));
        var whereTheAirSinks = GetCells(0.4f, 0.55f).Concat(GetCells(-0.55f, -0.4f)).Average(cell => planet.GetRainPerDay(cell));
        var average = planet.AverageRainPerDay;
        planet.Destroy();

        Assert.True(atTheEquator > 1.5f * whereTheAirSinks);
        Assert.InRange(average, 0.5f, 5);
    }

    private static IEnumerable<int> GetCells(float lowestY, float highestY)
    {
        return Enumerable.Range(0, Grid.CellCount).Where(cell => Grid.GetCenter(cell).Y >= lowestY && Grid.GetCenter(cell).Y <= highestY);
    }

    private static Vector3 GetCirculation(int cell)
    {
        var center = Grid.GetCenter(cell);
        var east = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, center));
        var latitude = Maths.Asin(center.Y);
        var place = new WindPlace
        {
            East = east,
            North = Vector3.Cross(center, east),
            Latitude = latitude,
            CosineOfLatitude = Maths.Cos(latitude)
        };
        return Wind.GetCirculation(place, 0, out _);
    }
}
