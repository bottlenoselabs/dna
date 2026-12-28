// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct MapShapes
{
    private ArrayFrozen<Aabb> _boxes;
    private ArrayFrozen<Slope> _slopes;
    private MemoryBlock _taken;
    private int _boxCount;
    private int _slopeCount;
    private Vector2 _bottomLeft;
    private float _tileSize;

    public readonly bool IsAlive => _boxes.IsAlive;

    [UnscopedRef]
    public readonly ReadOnlySpan<Aabb> Boxes => IsAlive ? _boxes.AsSpan() : default;

    [UnscopedRef]
    public readonly ReadOnlySpan<Slope> Slopes => IsAlive ? _slopes.AsSpan() : default;

    public static MapShapes Create(
        in Map map,
        Vector2 bottomLeft,
        float tileSize)
    {
        var shapes = new MapShapes
        {
            _taken = Memory.Allocator.Allocate<bool>(Math.Max(map.ColumnCount * map.RowCount, 1)),
            _bottomLeft = bottomLeft,
            _tileSize = tileSize
        };
        shapes.Find(map);
        shapes._boxes = ArrayFrozen.Create<Aabb>(Memory.Allocator, shapes._boxCount);
        shapes._slopes = ArrayFrozen.Create<Slope>(Memory.Allocator, shapes._slopeCount);
        shapes.Find(map);
        Memory.Allocator.Free(shapes._taken);
        return new MapShapes
        {
            _boxes = shapes._boxes,
            _slopes = shapes._slopes
        };
    }

    [EndsRef]
    public void Destroy()
    {
        _boxes.Destroy();
        _slopes.Destroy();
        this = default;
    }

    private void Find(in Map map)
    {
        _taken.AsSpan<bool>().Clear();
        _boxCount = 0;
        _slopeCount = 0;
        AddSlopes(map);
        AddBoxes(map);
    }

    private void AddSlopes(in Map map)
    {
        for (var row = 0; row < map.RowCount; row++)
        {
            for (var column = 0; column < map.ColumnCount; column++)
            {
                AddSlope(
                    map,
                    column,
                    row,
                    isRisingRight: true);
                AddSlope(
                    map,
                    column,
                    row,
                    isRisingRight: false);
            }
        }
    }

    private void AddSlope(
        in Map map,
        int column,
        int row,
        bool isRisingRight)
    {
        if (IsTaken(map, column, row))
        {
            return;
        }

        var steep = isRisingRight ? TileShape.SteepRisingRight : TileShape.SteepRisingLeft;
        var columnsPerRow = map.GetShape(column, row) == steep ? 1 : 2;
        var forward = isRisingRight ? 1 : -1;
        var rowCount = 0;
        while (IsSlopeRow(
            map,
            column + (forward * rowCount * columnsPerRow),
            row,
            rowCount,
            columnsPerRow,
            isRisingRight))
        {
            rowCount++;
        }

        if (rowCount == 0)
        {
            return;
        }

        var columnCount = rowCount * columnsPerRow;
        for (var i = 0; i < columnCount; i++)
        {
            Take(
                map,
                column + (forward * i),
                row,
                1,
                (i / columnsPerRow) + 1);
        }

        if (_slopes.IsAlive)
        {
            _slopes[_slopeCount] = new Slope
            {
                Box = GetBox(
                    isRisingRight ? column : column - columnCount + 1,
                    row,
                    columnCount,
                    rowCount),
                IsRisingRight = isRisingRight
            };
        }

        _slopeCount++;
    }

    private readonly bool IsSlopeRow(
        in Map map,
        int column,
        int bottomRow,
        int rowsUnder,
        int columnsPerRow,
        bool isRisingRight)
    {
        var forward = isRisingRight ? 1 : -1;
        for (var i = 0; i < columnsPerRow; i++)
        {
            var columnOfTile = column + (forward * i);
            var shape = GetSlopeShape(columnsPerRow, i, isRisingRight);
            var row = bottomRow + rowsUnder;
            if (map.GetShape(columnOfTile, row) != shape || IsTaken(map, columnOfTile, row))
            {
                return false;
            }

            for (var rowUnder = bottomRow; rowUnder < row; rowUnder++)
            {
                if (map.GetShape(columnOfTile, rowUnder) != TileShape.Solid || IsTaken(map, columnOfTile, rowUnder))
                {
                    return false;
                }
            }
        }

        return true;
    }

    public static TileShape GetSlopeShape(
        int columnsPerRow,
        int columnFromTheLowEnd,
        bool isRisingRight)
    {
        if (columnsPerRow == 1)
        {
            return isRisingRight ? TileShape.SteepRisingRight : TileShape.SteepRisingLeft;
        }

        if (columnFromTheLowEnd == 0)
        {
            return isRisingRight ? TileShape.GentleRisingRightLow : TileShape.GentleRisingLeftLow;
        }

        return isRisingRight ? TileShape.GentleRisingRightHigh : TileShape.GentleRisingLeftHigh;
    }

    private void AddBoxes(in Map map)
    {
        for (var row = 0; row < map.RowCount; row++)
        {
            for (var column = 0; column < map.ColumnCount; column++)
            {
                if (!IsFree(map, column, row))
                {
                    continue;
                }

                var columnCount = 1;
                while (IsFree(map, column + columnCount, row))
                {
                    columnCount++;
                }

                var rowCount = 1;
                while (IsRowFree(
                    map,
                    column,
                    row + rowCount,
                    columnCount))
                {
                    rowCount++;
                }

                Take(
                    map,
                    column,
                    row,
                    columnCount,
                    rowCount);
                AddBox(GetBox(
                    column,
                    row,
                    columnCount,
                    rowCount));
            }
        }
    }

    private void AddBox(in Aabb box)
    {
        if (_boxes.IsAlive)
        {
            _boxes[_boxCount] = box;
        }

        _boxCount++;
    }

    private readonly bool IsRowFree(
        in Map map,
        int column,
        int row,
        int columnCount)
    {
        for (var i = 0; i < columnCount; i++)
        {
            if (!IsFree(map, column + i, row))
            {
                return false;
            }
        }

        return true;
    }

    private readonly bool IsFree(
        in Map map,
        int column,
        int row)
    {
        return map.GetShape(column, row) != TileShape.None && !IsTaken(map, column, row);
    }

    private readonly bool IsTaken(
        in Map map,
        int column,
        int row)
    {
        return _taken.AsSpan<bool>()[(row * map.ColumnCount) + column];
    }

    private readonly void Take(
        in Map map,
        int column,
        int row,
        int columnCount,
        int rowCount)
    {
        var taken = _taken.AsSpan<bool>();
        for (var takenRow = row; takenRow < row + rowCount; takenRow++)
        {
            taken.Slice((takenRow * map.ColumnCount) + column, columnCount).Fill(true);
        }
    }

    private readonly Aabb GetBox(
        int column,
        int row,
        int columnCount,
        int rowCount)
    {
        var minimum = _bottomLeft + (new Vector2(column, row) * _tileSize);
        return new Aabb
        {
            Minimum = minimum,
            Maximum = minimum + (new Vector2(columnCount, rowCount) * _tileSize)
        };
    }
}
