// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct TileMap
{
    public const int LargestColumnOrRowCount = 32_768;
    public const int LargestTileCount = ushort.MaxValue;

    private const int CellsPerWord = sizeof(uint) / sizeof(ushort);

    private GpuHeap _cells;
    private ulong _tileSet;
    private Vector2 _tileSize;
    private Vector2 _halfPixelOfTile;
    private int _columnCount;
    private int _rowCount;
    private int _tileSetColumnCount;
    private int _tileSetRowCount;

    public readonly bool IsAlive => _cells.IsAlive;

    public readonly int ColumnCount => _columnCount;

    public readonly int RowCount => _rowCount;

    public readonly int TileCount => _tileSetColumnCount * _tileSetRowCount;

    public readonly Vector2 TileSize => _tileSize;

    internal readonly GpuSpan<uint> CellWords => _cells.GetGpuSpan<uint>(0, (int)(_cells.Size / sizeof(uint)));

    internal readonly ulong TileSet => _tileSet;

    internal readonly Vector2 HalfPixelOfTile => _halfPixelOfTile;

    internal readonly int TileSetColumnCount => _tileSetColumnCount;

    internal readonly int TileSetRowCount => _tileSetRowCount;

    public static Result<TileMap> Create(in TileMapOptions options)
    {
        if (options.ColumnCount is < 1 or > LargestColumnOrRowCount || options.RowCount is < 1 or > LargestColumnOrRowCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A TileMap has from 1 to {0} columns and rows, and {1} columns and {2} rows were asked for."u8, LargestColumnOrRowCount, options.ColumnCount, options.RowCount);
        }

        if (!options.TileSet.IsAlive)
        {
            return new Error(ErrorCode.Destroyed, "A TileMap needs the image of its tile set, and TileMapOptions.TileSet was destroyed, or never made."u8);
        }

        var tileCount = (long)options.TileSetColumnCount * options.TileSetRowCount;
        if (options.TileSetColumnCount < 1 || options.TileSetRowCount < 1 || tileCount > LargestTileCount)
        {
            return Error.Create(ErrorCode.OutOfRange, "A TileMap's tile set has from 1 to {0} tiles, and {1} columns and {2} rows of them were asked for."u8, LargestTileCount, options.TileSetColumnCount, options.TileSetRowCount);
        }

        var isAsLargeAsItsPixels = options.TileSize == Vector2.Zero;
        if (!isAsLargeAsItsPixels && (options.TileSize.X <= 0 || options.TileSize.Y <= 0))
        {
            return new Error(ErrorCode.OutOfRange, "A TileMap's TileSize is above zero across and up, or zero for tiles as large as their pixels."u8);
        }

        var tileSetCounts = new Vector2(options.TileSetColumnCount, options.TileSetRowCount);
        var pixelsPerTile = new Vector2(options.TileSet.Width, options.TileSet.Height) / tileSetCounts;
        var wordCount = ((options.ColumnCount * options.RowCount) + CellsPerWord - 1) / CellsPerWord;
        var cells = GpuDevice.CreateHeap((long)wordCount * sizeof(uint));
        if (cells.IsError)
        {
            return cells.Error;
        }

        cells.Value.GetSpan<uint>(0, wordCount).Clear();
        return new TileMap
        {
            _cells = cells.Value,
            _tileSet = options.TileSet.GpuId,
            _tileSize = isAsLargeAsItsPixels ? pixelsPerTile : options.TileSize,
            _halfPixelOfTile = new Vector2(0.5f) / pixelsPerTile,
            _columnCount = options.ColumnCount,
            _rowCount = options.RowCount,
            _tileSetColumnCount = options.TileSetColumnCount,
            _tileSetRowCount = options.TileSetRowCount
        };
    }

    public readonly void SetTile(
        int column,
        int row,
        int tile)
    {
        if (!IsAlive)
        {
            Checks.Fail("A TileMap's tile was set after the map was destroyed, or before it was made."u8);
            return;
        }

        if (column < 0 || column >= _columnCount || row < 0 || row >= _rowCount)
        {
            Checks.Fail(
                "A TileMap with {0} columns and {1} rows has no cell at column {2}, row {3}."u8,
                _columnCount,
                _rowCount,
                column,
                row);
            return;
        }

        if (tile < 0 || tile > TileCount)
        {
            Checks.Fail("A TileMap's tiles go from 1 to {0}, the last of its tile set, and 0 is no tile: {1} isn't one."u8, TileCount, tile);
            return;
        }

        var cellIndex = ((long)row * _columnCount) + column;
        _cells.Get<ushort>(cellIndex * sizeof(ushort)) = (ushort)tile;
    }

    public void Destroy()
    {
        _cells.Destroy();
        this = default;
    }
}
