// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

[AllowCopy]
internal readonly struct PlanetCells
{
    public ArrayFixed<PlanetNeighbors> Neighbors { get; private init; }

    public ArrayFixed<Vector3> Centers { get; private init; }

    public ArrayFixed<float> Shares { get; private init; }

    public static PlanetCells Create()
    {
        var cells = new PlanetCells
        {
            Neighbors = ArrayFixed.Create<PlanetNeighbors>(Memory.Allocator, PlanetGrid.CellCount),
            Centers = ArrayFixed.Create<Vector3>(Memory.Allocator, PlanetGrid.CellCount),
            Shares = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount)
        };
        var totalArea = 0f;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            totalArea += PlanetGrid.GetArea(cell);
        }

        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = cells.Neighbors.Add(PlanetGrid.GetNeighbors(cell));
            _ = cells.Centers.Add(PlanetGrid.GetCenter(cell));
            _ = cells.Shares.Add(PlanetGrid.GetArea(cell) / totalArea);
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
