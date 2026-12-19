// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[AllowCopy]
internal readonly struct Cells
{
    public ArrayFixed<Neighbors> Neighbors { get; private init; }

    public ArrayFixed<Vector3> Centers { get; private init; }

    public ArrayFixed<float> Shares { get; private init; }

    public static Cells Create()
    {
        var cells = new Cells
        {
            Neighbors = ArrayFixed.Create<Neighbors>(Memory.Allocator, Grid.CellCount),
            Centers = ArrayFixed.Create<Vector3>(Memory.Allocator, Grid.CellCount),
            Shares = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount)
        };
        var totalArea = 0f;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            totalArea += Grid.GetArea(cell);
        }

        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = cells.Neighbors.Add(Grid.GetNeighbors(cell));
            _ = cells.Centers.Add(Grid.GetCenter(cell));
            _ = cells.Shares.Add(Grid.GetArea(cell) / totalArea);
        }

        return cells;
    }

    public void Destroy()
    {
        Neighbors.Destroy();
        Centers.Destroy();
        Shares.Destroy();
    }
}
