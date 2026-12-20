// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct CollisionBoxes
{
    public const int LargestCellCount = 1_048_576;

    private const int LargestBoxInCellCount = int.MaxValue / (4 * sizeof(float));

    private MemoryBlock _cellStarts;
    private MemoryBlock _boxesInCells;
    private CollisionGrid _grid;

    public readonly bool IsAlive => !_cellStarts.IsEmpty;

    public static Result<CollisionBoxes> Create(ReadOnlySpan<Aabb2D> boxes, float cellSize)
    {
        if (!(cellSize > 0) || float.IsInfinity(cellSize))
        {
            return new Error(ErrorCode.OutOfRange, "A CollisionBoxes needs a cell size above zero, about as large as the largest thing that moves among its boxes."u8);
        }

        var bottomLeft = boxes.IsEmpty ? Vector2.Zero : boxes[0].Minimum;
        var topRight = bottomLeft;
        for (var i = 0; i < boxes.Length; i++)
        {
            ref readonly var box = ref boxes[i];
            var size = box.Maximum - box.Minimum;
            if (!(size.X > 0) || !(size.Y > 0))
            {
                return Error.Create(ErrorCode.OutOfRange, "A CollisionBoxes's box {0} has no size: its Maximum has to be right of and above its Minimum."u8, i);
            }

            bottomLeft = Vector2.Min(bottomLeft, box.Minimum);
            topRight = Vector2.Max(topRight, box.Maximum);
        }

        var cellsAcrossAndUp = (topRight - bottomLeft) / cellSize;
        var columnCount = Math.Max(MathF.Ceiling(cellsAcrossAndUp.X), 1);
        var rowCount = Math.Max(MathF.Ceiling(cellsAcrossAndUp.Y), 1);
        if (!(columnCount * rowCount <= LargestCellCount))
        {
            return Error.Create(ErrorCode.OutOfRange, "A CollisionBoxes has {0} cells at most, and its boxes need more with a cell size of {1}: make it larger."u8, LargestCellCount, cellSize);
        }

        var grid = new CollisionGrid
        {
            BottomLeft = bottomLeft,
            CellsPerUnit = 1 / cellSize,
            ColumnCount = (int)columnCount,
            RowCount = (int)rowCount
        };
        var boxInCellCount = CountBoxesInCells(grid, boxes);
        if (boxInCellCount > LargestBoxInCellCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A CollisionBoxes's boxes are in {0} cells in all, which is more than it holds: make its cell size larger than {1}."u8, boxInCellCount, cellSize);
        }

        var cellStarts = Memory.Allocator.Allocate<int>(grid.CellCount + 1);
        var boxesInCells = Memory.Allocator.Allocate<Aabb2D>(Math.Max((int)boxInCellCount, 1));
        Fill(
            grid,
            boxes,
            cellStarts.AsSpan<int>(),
            boxesInCells.AsSpan<Aabb2D>());
        return new CollisionBoxes
        {
            _cellStarts = cellStarts,
            _boxesInCells = boxesInCells,
            _grid = grid
        };
    }

    public readonly bool TryHitSegment(
        Vector2 start,
        Vector2 displacement,
        out CollisionHit hit)
    {
        var sweep = CollisionSweep.CreateForSegment(start, displacement);
        return TryHit(ref sweep, out hit);
    }

    public readonly bool TryHitBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 displacement,
        out CollisionHit hit)
    {
        var sweep = CollisionSweep.CreateForBox(center, halfSize, displacement);
        return TryHit(ref sweep, out hit);
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_boxesInCells);
        Memory.Allocator.Free(_cellStarts);
        this = default;
    }

    private static long CountBoxesInCells(in CollisionGrid grid, ReadOnlySpan<Aabb2D> boxes)
    {
        var count = 0L;
        for (var i = 0; i < boxes.Length; i++)
        {
            var cells = grid.GetCells(boxes[i]);
            count += (long)cells.ColumnCount * cells.RowCount;
        }

        return count;
    }

    private static void Fill(
        in CollisionGrid grid,
        ReadOnlySpan<Aabb2D> boxes,
        Span<int> cellStarts,
        Span<Aabb2D> boxesInCells)
    {
        cellStarts.Clear();
        for (var i = 0; i < boxes.Length; i++)
        {
            var cells = grid.GetCells(boxes[i]);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    var cell = (row * grid.ColumnCount) + column;
                    cellStarts[cell + 1]++;
                }
            }
        }

        for (var cell = 0; cell < grid.CellCount; cell++)
        {
            cellStarts[cell + 1] += cellStarts[cell];
        }

        var nextInCellsBlock = Memory.Allocator.Allocate<int>(grid.CellCount);
        var nextInCells = nextInCellsBlock.AsSpan<int>();
        cellStarts[..grid.CellCount].CopyTo(nextInCells);
        for (var i = 0; i < boxes.Length; i++)
        {
            var cells = grid.GetCells(boxes[i]);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    var cell = (row * grid.ColumnCount) + column;
                    boxesInCells[nextInCells[cell]] = boxes[i];
                    nextInCells[cell]++;
                }
            }
        }

        Memory.Allocator.Free(nextInCellsBlock);
    }

    private readonly bool TryHit(ref CollisionSweep sweep, out CollisionHit hit)
    {
        hit = default;
        if (!IsAlive)
        {
            Checks.Fail("A CollisionBoxes was asked for a hit after it was destroyed, or before it was made."u8);
            return false;
        }

        var cells = _grid.GetCells(sweep.Bounds);
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan<int>();
        ReadOnlySpan<Aabb2D> boxesInCells = _boxesInCells.AsSpan<Aabb2D>();
        for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
        {
            for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
            {
                var cell = (row * _grid.ColumnCount) + column;
                var end = cellStarts[cell + 1];
                for (var i = cellStarts[cell]; i < end; i++)
                {
                    sweep.Test(boxesInCells[i], i);
                }
            }
        }

        hit = sweep.Hit;
        return sweep.IsHit;
    }
}
