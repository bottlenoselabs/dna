// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetGridTests
{
    [Fact]
    public void EachCellIsFoundFromItsCenter()
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            Assert.Equal(cell, PlanetGrid.GetCell(PlanetGrid.GetCenter(cell)));
        }
    }

    [Fact]
    public void EachPointInACellIsFound()
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            Assert.Equal(cell, PlanetGrid.GetCell(PlanetGrid.GetDirection(cell, 0.02f, 0.02f)));
            Assert.Equal(cell, PlanetGrid.GetCell(PlanetGrid.GetDirection(cell, 0.98f, 0.02f)));
            Assert.Equal(cell, PlanetGrid.GetCell(PlanetGrid.GetDirection(cell, 0.98f, 0.98f)));
            Assert.Equal(cell, PlanetGrid.GetCell(PlanetGrid.GetDirection(cell, 0.02f, 0.98f)));
        }
    }

    [Fact]
    public void EachCellIsANeighborOfItsFourNeighbors()
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var neighbors = GetNeighbors(cell);

            Assert.Equal(4, neighbors.Distinct().Count());
            Assert.All(neighbors, neighbor => Assert.Contains(cell, GetNeighbors(neighbor)));
        }
    }

    [Fact]
    public void CellsCoverTheWholePlanetAndAreAboutTheSameSize()
    {
        var total = 0.0;
        var smallest = double.MaxValue;
        var largest = 0.0;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var bottomLeft = PlanetGrid.GetDirection(cell, 0, 0);
            var topRight = PlanetGrid.GetDirection(cell, 1, 1);
            var bottomRight = PlanetGrid.GetDirection(cell, 1, 0);
            var topLeft = PlanetGrid.GetDirection(cell, 0, 1);
            var normal = Vector3.Cross(topRight - bottomLeft, topLeft - bottomRight);
            Assert.True(Vector3.Dot(normal, PlanetGrid.GetCenter(cell)) > 0);
            var area = normal.Length() / 2.0;
            total += area;
            smallest = Math.Min(smallest, area);
            largest = Math.Max(largest, area);
        }

        Assert.Equal(4 * Math.PI, total, 0.02);
        Assert.InRange(largest / smallest, 1, 1.5);
    }

    private static int[] GetNeighbors(int cell)
    {
        var neighbors = PlanetGrid.GetNeighbors(cell);
        return [neighbors.Left, neighbors.Right, neighbors.Below, neighbors.Above];
    }
}
