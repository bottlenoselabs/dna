// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetAirTests : IDisposable
{
    private readonly ArrayFixed<float> _heights;
    private readonly PlanetCells _cells;
    private readonly PlanetAir _air;

    public PlanetAirTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        _heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(_heights, 1);
        _cells = PlanetCells.Create();
        _air = new PlanetAir(_heights, _cells);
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
        Assert.Equal(25, PlanetAir.GetCapacity(15), 0.01);
        Assert.True(PlanetAir.GetCapacity(30) > 2 * PlanetAir.GetCapacity(15));
        Assert.True(PlanetAir.GetCapacity(0) < PlanetAir.GetCapacity(15) / 2);
        Assert.True(PlanetAir.GetCapacity(-60) > 0);
    }

    [Fact]
    public void TradeWindsBlowWestAndWesterliesBlowEast()
    {
        var equator = PlanetGrid.GetCell(Vector3.Normalize(new Vector3(1, 0.05f, 0)));
        var middleNorth = PlanetGrid.GetCell(Vector3.Normalize(new Vector3(1, 1, 0)));
        var middleSouth = PlanetGrid.GetCell(Vector3.Normalize(new Vector3(1, -1, 0)));
        var east = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Vector3.UnitX));

        Assert.True(Vector3.Dot(_air.Winds[equator], east) < -0.9f);
        Assert.True(Vector3.Dot(_air.Winds[middleNorth], east) > 0.5f);
        Assert.True(Vector3.Dot(_air.Winds[middleSouth], east) > 0.5f);
    }

    [Fact]
    public void WindNeitherMakesNorLosesWater()
    {
        var sum = 0.0;
        var moved = 0.0;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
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
            var left = PlanetClimate.StepsPerDay;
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
        return Enumerable.Range(0, PlanetGrid.CellCount).Where(cell => PlanetGrid.GetCenter(cell).Y >= lowestY && PlanetGrid.GetCenter(cell).Y <= highestY);
    }
}
