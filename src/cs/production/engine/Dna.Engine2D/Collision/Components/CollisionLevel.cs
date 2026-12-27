// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct CollisionLevel
{
    public const int LargestCellCount = 1_048_576;

    private static int LargestShapeInCellCount => int.MaxValue / Unsafe.SizeOf<CollisionShape>();

    private MemoryBlock _shapes;
    private MemoryBlock _cellStarts;
    private MemoryBlock _shapesInCells;
    private CollisionGrid _grid;
    private int _shapeCount;

    public readonly bool IsAlive => !_cellStarts.IsEmpty;

    public readonly ReadOnlySpan<CollisionShape> Shapes => _shapes.AsSpan<CollisionShape>()[.._shapeCount];

    public static Result<CollisionLevel> Create(ReadOnlySpan<Aabb> boxes, float cellSize)
    {
        return Create(boxes, default, cellSize);
    }

    public static Result<CollisionLevel> Create(
        ReadOnlySpan<Aabb> boxes,
        ReadOnlySpan<Slope> slopes,
        float cellSize)
    {
        if (!(cellSize > 0) || float.IsInfinity(cellSize))
        {
            return new Error(ErrorCode.OutOfRange, "A CollisionLevel needs a cell size above zero, about as large as the largest thing that moves among its boxes."u8);
        }

        for (var i = 0; i < boxes.Length; i++)
        {
            if (!HasSize(boxes[i]))
            {
                return Error.Create(ErrorCode.OutOfRange, "A CollisionLevel's box {0} has no size: its Maximum has to be right of and above its Minimum."u8, i);
            }
        }

        for (var i = 0; i < slopes.Length; i++)
        {
            if (!HasSize(slopes[i].Box))
            {
                return Error.Create(ErrorCode.OutOfRange, "A CollisionLevel's slope {0} has no size: its box's Maximum has to be right of and above its Minimum."u8, i);
            }
        }

        var shapesBlock = Memory.Allocator.Allocate<CollisionShape>(Math.Max(boxes.Length + slopes.Length, 1));
        var shapes = shapesBlock.AsSpan<CollisionShape>()[..(boxes.Length + slopes.Length)];
        for (var i = 0; i < boxes.Length; i++)
        {
            shapes[i] = CollisionShape.CreateBox(boxes[i]);
        }

        for (var i = 0; i < slopes.Length; i++)
        {
            shapes[boxes.Length + i] = CollisionShape.CreateSlope(slopes[i]);
        }

        return CreateFromShapes(shapesBlock, shapes.Length, cellSize);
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

    public readonly bool TryHitBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 across,
        Vector2 displacement,
        out CollisionHit hit)
    {
        var sweep = CollisionSweep.CreateForTurnedBox(center, halfSize, across, displacement);
        return TryHit(ref sweep, out hit);
    }

    public readonly bool OverlapsBox(
        Vector2 center,
        Vector2 halfSize,
        Vector2 across)
    {
        if (!IsAlive)
        {
            Checks.Fail("A CollisionLevel was asked about a box after it was destroyed, or before it was made."u8);
            return false;
        }

        var sweep = CollisionSweep.CreateForTurnedBox(center, halfSize, across, Vector2.Zero);
        var cells = _grid.GetCells(sweep.Bounds);
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan<int>();
        ReadOnlySpan<CollisionShape> shapesInCells = _shapesInCells.AsSpan<CollisionShape>();
        for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
        {
            for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
            {
                var cell = (row * _grid.ColumnCount) + column;
                var end = cellStarts[cell + 1];
                for (var i = cellStarts[cell]; i < end; i++)
                {
                    if (sweep.Overlaps(shapesInCells[i]))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    [EndsRef]
    public void Destroy()
    {
        Memory.Allocator.Free(_shapesInCells);
        Memory.Allocator.Free(_cellStarts);
        Memory.Allocator.Free(_shapes);
        this = default;
    }

    private static bool HasSize(in Aabb box)
    {
        var size = box.Maximum - box.Minimum;
        return size.X > 0 && size.Y > 0;
    }

    private static Result<CollisionLevel> CreateFromShapes(
        MemoryBlock shapesBlock,
        int shapeCount,
        float cellSize)
    {
        ReadOnlySpan<CollisionShape> shapes = shapesBlock.AsSpan<CollisionShape>()[..shapeCount];
        var bottomLeft = shapes.IsEmpty ? Vector2.Zero : shapes[0].Bounds.Minimum;
        var topRight = bottomLeft;
        for (var i = 0; i < shapes.Length; i++)
        {
            bottomLeft = Vector2.Min(bottomLeft, shapes[i].Bounds.Minimum);
            topRight = Vector2.Max(topRight, shapes[i].Bounds.Maximum);
        }

        var cellsAcrossAndUp = (topRight - bottomLeft) / cellSize;
        var columnCount = Math.Max(MathF.Ceiling(cellsAcrossAndUp.X), 1);
        var rowCount = Math.Max(MathF.Ceiling(cellsAcrossAndUp.Y), 1);
        if (!(columnCount * rowCount <= LargestCellCount))
        {
            Memory.Allocator.Free(shapesBlock);
            return Error.Create(ErrorCode.OutOfRange, "A CollisionLevel has {0} cells at most, and its boxes need more with a cell size of {1}: make it larger."u8, LargestCellCount, cellSize);
        }

        var grid = new CollisionGrid
        {
            BottomLeft = bottomLeft,
            CellsPerUnit = 1 / cellSize,
            ColumnCount = (int)columnCount,
            RowCount = (int)rowCount
        };
        var shapeInCellCount = CountShapesInCells(grid, shapes);
        if (shapeInCellCount > LargestShapeInCellCount)
        {
            Memory.Allocator.Free(shapesBlock);
            return Error.Create(ErrorCode.OutOfRange, "A CollisionLevel's boxes are in {0} cells in all, which is more than it holds: make its cell size larger than {1}."u8, shapeInCellCount, cellSize);
        }

        var cellStarts = Memory.Allocator.Allocate<int>(grid.CellCount + 1);
        var shapesInCells = Memory.Allocator.Allocate<CollisionShape>(Math.Max((int)shapeInCellCount, 1));
        Fill(
            grid,
            shapes,
            cellStarts.AsSpan<int>(),
            shapesInCells.AsSpan<CollisionShape>());
        return new CollisionLevel
        {
            _shapes = shapesBlock,
            _shapeCount = shapeCount,
            _cellStarts = cellStarts,
            _shapesInCells = shapesInCells,
            _grid = grid
        };
    }

    private static long CountShapesInCells(in CollisionGrid grid, ReadOnlySpan<CollisionShape> shapes)
    {
        var count = 0L;
        for (var i = 0; i < shapes.Length; i++)
        {
            var cells = grid.GetCells(shapes[i].Bounds);
            count += (long)cells.ColumnCount * cells.RowCount;
        }

        return count;
    }

    private static void Fill(
        in CollisionGrid grid,
        ReadOnlySpan<CollisionShape> shapes,
        Span<int> cellStarts,
        Span<CollisionShape> shapesInCells)
    {
        cellStarts.Clear();
        for (var i = 0; i < shapes.Length; i++)
        {
            var cells = grid.GetCells(shapes[i].Bounds);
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
        for (var i = 0; i < shapes.Length; i++)
        {
            var cells = grid.GetCells(shapes[i].Bounds);
            for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
            {
                for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
                {
                    var cell = (row * grid.ColumnCount) + column;
                    shapesInCells[nextInCells[cell]] = shapes[i];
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
            Checks.Fail("A CollisionLevel was asked for a hit after it was destroyed, or before it was made."u8);
            return false;
        }

        var cells = _grid.GetCells(sweep.Bounds);
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan<int>();
        ReadOnlySpan<CollisionShape> shapesInCells = _shapesInCells.AsSpan<CollisionShape>();
        for (var row = cells.FirstRow; row < cells.FirstRow + cells.RowCount; row++)
        {
            for (var column = cells.FirstColumn; column < cells.FirstColumn + cells.ColumnCount; column++)
            {
                var cell = (row * _grid.ColumnCount) + column;
                var end = cellStarts[cell + 1];
                for (var i = cellStarts[cell]; i < end; i++)
                {
                    sweep.Test(shapesInCells[i], i);
                }
            }
        }

        hit = sweep.Hit;
        return sweep.IsHit;
    }
}
