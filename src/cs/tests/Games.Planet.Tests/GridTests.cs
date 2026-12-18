// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class GridTests
{
    [Fact]
    public void EachCellIsFoundFromItsCenter()
    {
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            Assert.Equal(cell, Grid.GetCell(Grid.GetCenter(cell)));
        }
    }

    [Fact]
    public void EachPointInACellIsFound()
    {
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            Assert.Equal(cell, Grid.GetCell(Grid.GetDirection(cell, 0.02f, 0.02f)));
            Assert.Equal(cell, Grid.GetCell(Grid.GetDirection(cell, 0.98f, 0.02f)));
            Assert.Equal(cell, Grid.GetCell(Grid.GetDirection(cell, 0.98f, 0.98f)));
            Assert.Equal(cell, Grid.GetCell(Grid.GetDirection(cell, 0.02f, 0.98f)));
        }
    }

    [Fact]
    public void EachCellIsANeighborOfItsFourNeighbors()
    {
        for (var cell = 0; cell < Grid.CellCount; cell++)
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
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var normal = Vector3.Cross(Grid.GetDirection(cell, 1, 1) - Grid.GetDirection(cell, 0, 0), Grid.GetDirection(cell, 0, 1) - Grid.GetDirection(cell, 1, 0));
            Assert.True(Vector3.Dot(normal, Grid.GetCenter(cell)) > 0);
            var area = (double)Grid.GetArea(cell);
            total += area;
            smallest = Math.Min(smallest, area);
            largest = Math.Max(largest, area);
        }

        Assert.Equal(4 * Math.PI, total, 0.02);
        Assert.InRange(largest / smallest, 1, 1.5);
    }

    private static int[] GetNeighbors(int cell)
    {
        var neighbors = Grid.GetNeighbors(cell);
        return [neighbors.Left, neighbors.Right, neighbors.Below, neighbors.Above];
    }
}
