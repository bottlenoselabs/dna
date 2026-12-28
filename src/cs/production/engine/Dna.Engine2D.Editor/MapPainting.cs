// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal static class MapPainting
{
    private const int NoTile = 0;

    public static MapCell GetCell(in MapEditing editing, Vector2 position)
    {
        var cell = (position - editing.BottomLeft) / editing.TileSize;
        return new MapCell
        {
            Column = (int)MathF.Floor(cell.X),
            Row = (int)MathF.Floor(cell.Y)
        };
    }

    public static bool PaintLine(
        ref MapHistory history,
        ref Map map,
        in MapEditing place,
        MapCell from,
        MapCell to,
        int tile,
        ReadOnlySpan<Aabb> keptClear)
    {
        var isChanged = false;
        var start = new Vector2(from.Column, from.Row);
        var end = new Vector2(to.Column, to.Row);
        var stepCount = Math.Max(Math.Abs(to.Column - from.Column), Math.Abs(to.Row - from.Row));
        for (var step = 0; step <= stepCount; step++)
        {
            var cell = stepCount == 0 ? start : Vector2.Lerp(start, end, (float)step / stepCount);
            isChanged |= PaintTile(
                ref history,
                ref map,
                place,
                (int)MathF.Round(cell.X),
                (int)MathF.Round(cell.Y),
                tile,
                keptClear);
        }

        return isChanged;
    }

    public static bool CanPaint(
        in Map map,
        in MapEditing place,
        int column,
        int row,
        int tile,
        ReadOnlySpan<Aabb> keptClear)
    {
        if (!map.Has(column, row))
        {
            return false;
        }

        if (tile == NoTile || map.GetShapeOfTile(tile) == TileShape.None)
        {
            return true;
        }

        var minimum = place.BottomLeft + (new Vector2(column, row) * place.TileSize);
        var maximum = minimum + new Vector2(place.TileSize);
        foreach (ref readonly var box in keptClear)
        {
            var isOverlapping = box.Minimum.X < maximum.X
                && box.Maximum.X > minimum.X
                && box.Minimum.Y < maximum.Y
                && box.Maximum.Y > minimum.Y;
            if (isOverlapping)
            {
                return false;
            }
        }

        return true;
    }

    public static MapSlope GetSlope(
        in Map map,
        MapCell from,
        MapCell to,
        bool isSteep)
    {
        if (!map.Has(from.Column, from.Row))
        {
            return default;
        }

        var columnsPerRow = isSteep ? 1 : 2;
        var isRightward = to.Column >= from.Column;
        var isUpward = to.Row >= from.Row;
        var columnCount = Math.Abs(to.Column - from.Column) + 1;
        var columnsInMap = isRightward ? map.ColumnCount - from.Column : from.Column + 1;
        var rowsInMap = isUpward ? map.RowCount - from.Row : from.Row + 1;
        var rowCount = (columnCount + columnsPerRow - 1) / columnsPerRow;
        rowCount = Math.Min(rowCount, Math.Min(columnsInMap / columnsPerRow, rowsInMap));
        if (rowCount == 0)
        {
            return default;
        }

        var toOtherEnd = ((rowCount * columnsPerRow) - 1) * (isRightward ? 1 : -1);
        return new MapSlope
        {
            LowColumn = isUpward ? from.Column : from.Column + toOtherEnd,
            BottomRow = isUpward ? from.Row : from.Row - rowCount + 1,
            RowCount = rowCount,
            ColumnsPerRow = columnsPerRow,
            IsRisingRight = isRightward == isUpward
        };
    }

    public static bool HasSlopeTiles(in Map map, bool isSteep)
    {
        var columnsPerRow = isSteep ? 1 : 2;
        var isWhole = map.FindTile(TileShape.Solid) != NoTile;
        for (var column = 0; column < columnsPerRow; column++)
        {
            isWhole &= map.FindTile(MapShapes.GetSlopeShape(columnsPerRow, column, true)) != NoTile;
            isWhole &= map.FindTile(MapShapes.GetSlopeShape(columnsPerRow, column, false)) != NoTile;
        }

        return isWhole;
    }

    public static bool CanPaintSlope(
        in Map map,
        in MapEditing place,
        in MapSlope slope,
        ReadOnlySpan<Aabb> keptClear)
    {
        if (slope.RowCount == 0 || !HasSlopeTiles(map, slope.ColumnsPerRow == 1))
        {
            return false;
        }

        for (var i = 0; i < slope.RowCount * slope.ColumnsPerRow; i++)
        {
            var column = GetSlopeColumn(slope, i);
            var topRow = slope.BottomRow + (i / slope.ColumnsPerRow);
            for (var row = slope.BottomRow; row <= topRow; row++)
            {
                var canPaint = CanPaint(
                    map,
                    place,
                    column,
                    row,
                    GetSlopeTile(map, slope, i, row == topRow),
                    keptClear);
                if (!canPaint)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public static bool PaintSlope(
        ref MapHistory history,
        ref Map map,
        in MapEditing place,
        in MapSlope slope,
        ReadOnlySpan<Aabb> keptClear)
    {
        if (!CanPaintSlope(map, place, slope, keptClear))
        {
            return false;
        }

        var isChanged = false;
        for (var i = 0; i < slope.RowCount * slope.ColumnsPerRow; i++)
        {
            var column = GetSlopeColumn(slope, i);
            var topRow = slope.BottomRow + (i / slope.ColumnsPerRow);
            for (var row = slope.BottomRow; row <= topRow; row++)
            {
                isChanged |= SetTile(
                    ref history,
                    ref map,
                    column,
                    row,
                    GetSlopeTile(map, slope, i, row == topRow));
            }
        }

        return isChanged;
    }

    private static bool PaintTile(
        ref MapHistory history,
        ref Map map,
        in MapEditing place,
        int column,
        int row,
        int tile,
        ReadOnlySpan<Aabb> keptClear)
    {
        var canPaint = CanPaint(
            map,
            place,
            column,
            row,
            tile,
            keptClear);
        return canPaint && SetTile(
            ref history,
            ref map,
            column,
            row,
            tile);
    }

    private static bool SetTile(
        ref MapHistory history,
        ref Map map,
        int column,
        int row,
        int tile)
    {
        if (map.GetTile(column, row) == tile)
        {
            return false;
        }

        var toOtherHalf = GetColumnsToOtherHalf(map.GetShape(column, row));
        if (toOtherHalf != 0)
        {
            history.SetTile(
                ref map,
                column + toOtherHalf,
                row,
                NoTile);
        }

        history.SetTile(
            ref map,
            column,
            row,
            tile);
        return true;
    }

    private static int GetColumnsToOtherHalf(TileShape shape)
    {
        return shape switch
        {
            TileShape.GentleRisingRightLow or TileShape.GentleRisingLeftHigh => 1,
            TileShape.GentleRisingRightHigh or TileShape.GentleRisingLeftLow => -1,
            _ => 0
        };
    }

    private static int GetSlopeColumn(in MapSlope slope, int columnFromTheLowEnd)
    {
        return slope.IsRisingRight ? slope.LowColumn + columnFromTheLowEnd : slope.LowColumn - columnFromTheLowEnd;
    }

    private static int GetSlopeTile(
        in Map map,
        in MapSlope slope,
        int columnFromTheLowEnd,
        bool isOnTop)
    {
        if (!isOnTop)
        {
            return map.FindTile(TileShape.Solid);
        }

        var shape = MapShapes.GetSlopeShape(
            slope.ColumnsPerRow,
            columnFromTheLowEnd % slope.ColumnsPerRow,
            slope.IsRisingRight);
        return map.FindTile(shape);
    }
}
