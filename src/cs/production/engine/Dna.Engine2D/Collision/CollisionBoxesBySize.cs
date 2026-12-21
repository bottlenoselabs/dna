// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionBoxesBySize
{
    private const int MostGrids = 16;
    private const int CellsPerBox = 16;
    private const int FewestCellsPerSide = 4;

    private MemoryBlock _grids;
    private MemoryBlock _gridOfBoxes;
    private MemoryBlock _cellStarts;
    private MemoryBlock _boxes;
    private MemoryBlock _boxIndices;
    private int _gridCount;

    public void Fill(ReadOnlySpan<CollisionShape> boxes)
    {
        CollisionMemoryFunctions.Reserve<CollisionWrappedGrid>(ref _grids, MostGrids);
        CollisionMemoryFunctions.Reserve<int>(ref _gridOfBoxes, boxes.Length);
        var gridOfBoxes = _gridOfBoxes.AsSpan<int>();
        _gridCount = FindGrids(boxes, _grids.AsSpan<CollisionWrappedGrid>(), gridOfBoxes);
        var grids = _grids.AsSpan<CollisionWrappedGrid>()[.._gridCount];
        var cellCount = 0;
        for (var i = 0; i < grids.Length; i++)
        {
            grids[i].CellsPerUnit = 1 / grids[i].CellSize;
            grids[i].CellsPerSide = GetCellsPerSide(grids[i].BoxCount);
            grids[i].FirstCell = cellCount;
            cellCount += grids[i].CellCount;
        }

        CollisionMemoryFunctions.Reserve<int>(ref _cellStarts, cellCount + 1);
        var cellStarts = _cellStarts.AsSpan<int>()[..(cellCount + 1)];
        cellStarts.Clear();
        for (var i = 0; i < boxes.Length; i++)
        {
            ref readonly var grid = ref grids[gridOfBoxes[i]];
            var cells = grid.GetCells(boxes[i].Bounds);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    cellStarts[grid.GetCell(column, row)]++;
                }
            }
        }

        var boxInCellCount = 0;
        for (var cell = 0; cell < cellCount; cell++)
        {
            boxInCellCount += cellStarts[cell];
            cellStarts[cell] = boxInCellCount;
        }

        cellStarts[cellCount] = boxInCellCount;
        CollisionMemoryFunctions.Reserve<CollisionShape>(ref _boxes, boxInCellCount);
        CollisionMemoryFunctions.Reserve<int>(ref _boxIndices, boxInCellCount);
        var boxesInCells = _boxes.AsSpan<CollisionShape>();
        var boxIndices = _boxIndices.AsSpan<int>();
        for (var i = boxes.Length - 1; i >= 0; i--)
        {
            ref readonly var grid = ref grids[gridOfBoxes[i]];
            var cells = grid.GetCells(boxes[i].Bounds);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    var cell = grid.GetCell(column, row);
                    cellStarts[cell]--;
                    var boxInCell = cellStarts[cell];
                    boxesInCells[boxInCell] = boxes[i];
                    boxIndices[boxInCell] = i;
                }
            }
        }
    }

    public readonly bool TryHit(ref CollisionSweep sweep)
    {
        ReadOnlySpan<CollisionWrappedGrid> grids = _grids.AsSpan<CollisionWrappedGrid>()[.._gridCount];
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan<int>();
        ReadOnlySpan<CollisionShape> boxesInCells = _boxes.AsSpan<CollisionShape>();
        for (var i = 0; i < grids.Length; i++)
        {
            ref readonly var grid = ref grids[i];
            var cells = grid.GetCells(sweep.Bounds);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    var cell = grid.GetCell(column, row);
                    var end = cellStarts[cell + 1];
                    for (var boxInCell = cellStarts[cell]; boxInCell < end; boxInCell++)
                    {
                        sweep.Test(boxesInCells[boxInCell], boxInCell);
                    }
                }
            }
        }

        return sweep.IsHit;
    }

    public readonly int GetBoxIndex(int boxInCell)
    {
        return _boxIndices.AsSpan<int>()[boxInCell];
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_boxIndices);
        Memory.Allocator.Free(_boxes);
        Memory.Allocator.Free(_cellStarts);
        Memory.Allocator.Free(_gridOfBoxes);
        Memory.Allocator.Free(_grids);
        this = default;
    }

    private static int FindGrids(
        ReadOnlySpan<CollisionShape> boxes,
        Span<CollisionWrappedGrid> grids,
        Span<int> gridOfBoxes)
    {
        var gridCount = 0;
        for (var i = 0; i < boxes.Length; i++)
        {
            var cellSize = CollisionWrappedGrid.GetCellSize(boxes[i].Bounds);
            var grid = FindGrid(grids[..gridCount], cellSize);
            if (grid == gridCount)
            {
                grids[grid] = default;
                gridCount++;
            }

            grids[grid].CellSize = Math.Max(grids[grid].CellSize, cellSize);
            grids[grid].BoxCount++;
            gridOfBoxes[i] = grid;
        }

        return gridCount;
    }

    private static int FindGrid(ReadOnlySpan<CollisionWrappedGrid> grids, float cellSize)
    {
        var largest = 0;
        for (var i = 0; i < grids.Length; i++)
        {
            if (grids[i].CellSize == cellSize)
            {
                return i;
            }

            if (grids[i].CellSize > grids[largest].CellSize)
            {
                largest = i;
            }
        }

        return grids.Length < MostGrids ? grids.Length : largest;
    }

    private static int GetCellsPerSide(int boxCount)
    {
        var cellsPerSide = FewestCellsPerSide;
        while ((long)cellsPerSide * cellsPerSide < (long)CellsPerBox * boxCount)
        {
            cellsPerSide *= 2;
        }

        return cellsPerSide;
    }
}
