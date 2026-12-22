// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D;

public partial struct Map
{
    internal readonly ReadOnlySpan<byte> Path => _path.Bytes;

    internal ulong Hash
    {
        readonly get => _cookedHash;
        set => _cookedHash = value;
    }

    internal readonly ushort GetSymbol(int tile)
    {
        return _symbols.AsSpan<ushort>()[tile - 1];
    }

    internal readonly TileShape GetShapeOfTile(int tile)
    {
        return _shapes.AsSpan<TileShape>()[tile - 1];
    }

    internal readonly ReadOnlySpan<byte> GetTileName(int tile)
    {
        return GetName(_kindCount + tile - 1);
    }

    internal readonly int FindTile(TileShape shape)
    {
        for (var tile = 1; tile <= _tileCount; tile++)
        {
            if (GetShapeOfTile(tile) == shape && GetSymbol(tile) != 0)
            {
                return tile;
            }
        }

        return 0;
    }

    internal readonly bool Has(int column, int row)
    {
        return column >= 0 && column < _columnCount && row >= 0 && row < _rowCount;
    }

    internal readonly void SetTile(
        int column,
        int row,
        int tile)
    {
        _cells.AsSpan<ushort>()[(row * _columnCount) + column] = (ushort)tile;
    }

    internal readonly bool HasSameSize(in Map other)
    {
        return _columnCount == other._columnCount && _rowCount == other._rowCount && _tileCount == other._tileCount;
    }

    internal readonly bool HasSameTiles(in Map other)
    {
        return _cells.Bytes.SequenceEqual(other._cells.Bytes) && _shapes.Bytes.SequenceEqual(other._shapes.Bytes);
    }

    private readonly ReadOnlySpan<byte> GetName(int number)
    {
        ReadOnlySpan<byte> names = _names.Bytes;
        for (var i = 0; i < number; i++)
        {
            names = names[(sizeof(int) + BinaryPrimitives.ReadInt32LittleEndian(names))..];
        }

        return names.Slice(sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(names));
    }
}
