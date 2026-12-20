// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
internal struct CollisionGrid
{
    public Vector2 BottomLeft;
    public float CellsPerUnit;
    public int ColumnCount;
    public int RowCount;

    public readonly int CellCount => ColumnCount * RowCount;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly CollisionCells GetCells(in Aabb2D box)
    {
        var lastOfAll = new Vector2(ColumnCount - 1, RowCount - 1);
        var cellsToMinimum = (box.Minimum - BottomLeft) * CellsPerUnit;
        var cellsToMaximum = (box.Maximum - BottomLeft) * CellsPerUnit;
        var first = Vector2.Clamp(new Vector2(MathF.Floor(cellsToMinimum.X), MathF.Floor(cellsToMinimum.Y)), Vector2.Zero, lastOfAll);
        var last = Vector2.Clamp(new Vector2(MathF.Floor(cellsToMaximum.X), MathF.Floor(cellsToMaximum.Y)), Vector2.Zero, lastOfAll);
        return new CollisionCells
        {
            FirstColumn = (int)first.X,
            FirstRow = (int)first.Y,
            ColumnCount = (int)last.X - (int)first.X + 1,
            RowCount = (int)last.Y - (int)first.Y + 1
        };
    }
}
