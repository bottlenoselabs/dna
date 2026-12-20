// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionWrappedGrid
{
    public float CellSize;
    public float CellsPerUnit;
    public int CellsPerSide;
    public int FirstCell;
    public int BoxCount;

    private const float SmallestCellSize = 1e-30f;
    private const float LargestCellSize = 1e30f;
    private const float FarthestColumnOrRow = 1_000_000_000;

    public readonly int CellCount => CellsPerSide * CellsPerSide;

    public static float GetCellSize(in Aabb2D box)
    {
        var size = box.Maximum - box.Minimum;
        var longestSide = Math.Max(size.X, size.Y);
        var cellSize = 1f;
        while (cellSize < longestSide && cellSize < LargestCellSize)
        {
            cellSize *= 2;
        }

        while (cellSize / 2 >= longestSide && cellSize > SmallestCellSize)
        {
            cellSize /= 2;
        }

        return cellSize;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly CollisionCells GetCells(in Aabb2D box)
    {
        var farthest = new Vector2(FarthestColumnOrRow);
        var cellsToMinimum = box.Minimum * CellsPerUnit;
        var cellsToMaximum = box.Maximum * CellsPerUnit;
        var first = Vector2.Clamp(new Vector2(MathF.Floor(cellsToMinimum.X), MathF.Floor(cellsToMinimum.Y)), -farthest, farthest);
        var last = Vector2.Clamp(new Vector2(MathF.Floor(cellsToMaximum.X), MathF.Floor(cellsToMaximum.Y)), -farthest, farthest);
        return new CollisionCells
        {
            FirstColumn = (int)first.X,
            FirstRow = (int)first.Y,
            ColumnCount = Math.Min((int)last.X - (int)first.X + 1, CellsPerSide),
            RowCount = Math.Min((int)last.Y - (int)first.Y + 1, CellsPerSide)
        };
    }

    public readonly int GetCell(int column, int row)
    {
        var lastColumnOrRow = CellsPerSide - 1;
        var wrappedColumn = column & lastColumnOrRow;
        var wrappedRow = row & lastColumnOrRow;
        return FirstCell + (wrappedRow * CellsPerSide) + wrappedColumn;
    }
}
