// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionBoxesBySize
{
    private const int MostGrids = 16;
    private const int CellsPerBox = 16;
    private const int FewestCellsPerSide = 4;

    private ArrayBounded<CollisionWrappedGrid> _grids;
    private ArrayFrozen<int> _cellStarts;
    private ArrayFrozen<CollisionShape> _boxes;
    private ArrayFrozen<int> _boxIndices;

    public static CollisionBoxesBySize Create(MemoryStack stack, ReadOnlySpan<CollisionShape> boxes)
    {
        var boxesBySize = new CollisionBoxesBySize { _grids = stack.CreateArrayBounded<CollisionWrappedGrid>(MostGrids) };
        boxesBySize.Fill(stack, boxes);
        return boxesBySize;
    }

    public readonly bool TryHit(ref CollisionSweep sweep)
    {
        ReadOnlySpan<CollisionWrappedGrid> grids = _grids.AsSpan();
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan();
        ReadOnlySpan<CollisionShape> boxesInCells = _boxes.AsSpan();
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
        return _boxIndices[boxInCell];
    }

    private void Fill(MemoryStack stack, ReadOnlySpan<CollisionShape> boxes)
    {
        var gridOfBoxesArray = stack.CreateArrayBounded<int>(boxes.Length);
        FindGrids(boxes, _grids, gridOfBoxesArray);
        ReadOnlySpan<int> gridOfBoxes = gridOfBoxesArray.AsSpan();
        var grids = _grids.AsSpan();
        var cellCount = 0;
        for (var i = 0; i < grids.Length; i++)
        {
            grids[i].CellsPerUnit = 1 / grids[i].CellSize;
            grids[i].CellsPerSide = GetCellsPerSide(grids[i].BoxCount);
            grids[i].FirstCell = cellCount;
            cellCount += grids[i].CellCount;
        }

        _cellStarts = stack.CreateArrayFrozen<int>(cellCount + 1);
        var cellStarts = _cellStarts.AsSpan();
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
        _boxes = stack.CreateArrayFrozen<CollisionShape>(boxInCellCount);
        _boxIndices = stack.CreateArrayFrozen<int>(boxInCellCount);
        var boxesInCells = _boxes.AsSpan();
        var boxIndices = _boxIndices.AsSpan();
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

    private static void FindGrids(
        ReadOnlySpan<CollisionShape> boxes,
        ArrayBounded<CollisionWrappedGrid> grids,
        ArrayBounded<int> gridOfBoxes)
    {
        for (var i = 0; i < boxes.Length; i++)
        {
            var cellSize = CollisionWrappedGrid.GetCellSize(boxes[i].Bounds);
            var grid = FindGrid(grids.AsSpan(), cellSize);
            if (grid == grids.Count)
            {
                _ = grids.Add(default);
            }

            grids[grid].CellSize = Math.Max(grids[grid].CellSize, cellSize);
            grids[grid].BoxCount++;
            _ = gridOfBoxes.Add(grid);
        }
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
