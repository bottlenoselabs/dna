// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct Map
{
    public const int LargestColumnOrRowCount = 4_096;
    public const int LargestTileCount = ushort.MaxValue;

    private const int CookedVersion = LargestColumnOrRowCount + 4;
    private const int CookedHeaderBytes = 6 * sizeof(int);
    private const int CookedEntityBytes = sizeof(int) + (2 * sizeof(float));

    private ArrayFrozen<ushort> _cells;
    private ArrayFrozen<TileShape> _shapes;
    private ArrayFrozen<MapEntity> _entities;
    private ArrayFrozen<byte> _names;
    private StringBounded _path;
    private int _columnCount;
    private int _rowCount;
    private int _kindCount;

    public readonly bool IsAlive => _cells.IsAlive;

    public readonly int ColumnCount => _columnCount;

    public readonly int RowCount => _rowCount;

    public readonly int TileCount => _shapes.Count;

    [UnscopedRef]
    public readonly ReadOnlySpan<MapEntity> Entities => _entities.AsSpan();

    [UnscopedRef]
    internal readonly StringSpan Path => _path;

    internal ulong Hash { readonly get; private set; }

    public static Result<Map> ReadFromFile(StringSpan path)
    {
        var file = Assets.Open(path);
        var read = file.ReadAll(Memory.Allocator, out var block);
        file.Close();
        if (read.IsError)
        {
            return read.Error;
        }

        if (!IsCooked(block.Bytes))
        {
            Memory.Allocator.Free(block);
            return Error.Create(ErrorCode.FileDamaged, "The map '{0}' isn't one that Assetyard cooked."u8, path);
        }

        return CreateFromCooked(path, block);
    }

    public readonly int GetTile(int column, int row)
    {
        var isInMap = column >= 0 && column < _columnCount && row >= 0 && row < _rowCount;
        return isInMap ? _cells[(row * _columnCount) + column] : 0;
    }

    public readonly TileShape GetShape(int column, int row)
    {
        var tile = GetTile(column, row);
        return tile == 0 ? TileShape.None : _shapes[tile - 1];
    }

    [UnscopedRef]
    public readonly StringSpan GetKindName(int kind)
    {
        if (kind < 0 || kind >= _kindCount)
        {
            Checks.Fail("A map has {0} kinds of entities, from 0, and {1} isn't one."u8, _kindCount, kind);
            return default;
        }

        ReadOnlySpan<byte> names = _names.AsSpan();
        for (var i = 0; i < kind; i++)
        {
            names = names[(sizeof(int) + BinaryPrimitives.ReadInt32LittleEndian(names))..];
        }

        return names.Slice(sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(names));
    }

    public readonly ulong GetHash()
    {
        var hash = FileHash.Add(FileHash.Start, (uint)_columnCount);
        hash = FileHash.Add(hash, (uint)_rowCount);
        foreach (var tile in _cells)
        {
            hash = FileHash.Add(hash, tile);
        }

        foreach (var shape in _shapes)
        {
            hash = FileHash.Add(hash, (uint)shape);
        }

        foreach (ref readonly var entity in Entities)
        {
            hash = FileHash.Add(hash, GetKindName(entity.Kind).AsUtf8());
            hash = FileHash.Add(hash, BitConverter.SingleToUInt32Bits(entity.Position.X));
            hash = FileHash.Add(hash, BitConverter.SingleToUInt32Bits(entity.Position.Y));
        }

        return hash;
    }

    [EndsRef]
    public void Destroy()
    {
        _path.Destroy();
        _names.Destroy();
        _entities.Destroy();
        _shapes.Destroy();
        _cells.Destroy();
        this = default;
    }

    internal readonly bool HasSameSize(in Map other)
    {
        return _columnCount == other._columnCount && _rowCount == other._rowCount && TileCount == other.TileCount;
    }

    private static Result<Map> CreateFromCooked(StringSpan path, MemoryBlock cooked)
    {
        ReadOnlySpan<byte> bytes = cooked.Bytes;
        var cookedHash = FileHash.Create(bytes);
        var columnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var rowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var tileCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var kindCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var entityCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[20..]);
        var cellCount = columnCount * rowCount;
        var cookedShapes = bytes.Slice(CookedHeaderBytes, tileCount);
        var cookedCells = bytes.Slice(CookedHeaderBytes + tileCount, cellCount * sizeof(ushort));
        var entitiesStart = CookedHeaderBytes + tileCount + cookedCells.Length;
        var cookedEntities = bytes.Slice(entitiesStart, entityCount * CookedEntityBytes);
        var cookedNames = bytes[(entitiesStart + cookedEntities.Length)..];

        var cells = ArrayFrozen.Create<ushort>(Memory.Allocator, cellCount);
        for (var i = 0; i < cellCount; i++)
        {
            cells[i] = BinaryPrimitives.ReadUInt16LittleEndian(cookedCells[(i * sizeof(ushort))..]);
        }

        var shapes = ArrayFrozen.Create<TileShape>(Memory.Allocator, tileCount);
        for (var i = 0; i < tileCount; i++)
        {
            shapes[i] = (TileShape)cookedShapes[i];
        }

        var entities = ArrayFrozen.Create<MapEntity>(Memory.Allocator, entityCount);
        for (var i = 0; i < entityCount; i++)
        {
            entities[i] = ReadEntity(cookedEntities[(i * CookedEntityBytes)..]);
        }

        var names = ArrayFrozen.Create<byte>(Memory.Allocator, cookedNames.Length);
        cookedNames.CopyTo(names.AsSpan());
        var ownPath = StringBounded.Create(Memory.Allocator, path.Length);
        _ = ownPath.Append(path);
        Memory.Allocator.Free(cooked);
        return new Map
        {
            _cells = cells,
            _shapes = shapes,
            _entities = entities,
            _names = names,
            _path = ownPath,
            _columnCount = columnCount,
            _rowCount = rowCount,
            _kindCount = kindCount,
            Hash = cookedHash
        };
    }

    private static MapEntity ReadEntity(ReadOnlySpan<byte> bytes)
    {
        return new MapEntity
        {
            Kind = BinaryPrimitives.ReadInt32LittleEndian(bytes),
            Position = new Vector2(BinaryPrimitives.ReadSingleLittleEndian(bytes[4..]), BinaryPrimitives.ReadSingleLittleEndian(bytes[8..]))
        };
    }

    private static bool IsCooked(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < CookedHeaderBytes || BinaryPrimitives.ReadInt32LittleEndian(bytes) != CookedVersion)
        {
            return false;
        }

        var columnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var rowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var tileCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var kindCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var entityCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[20..]);
        var isInRange = columnCount is >= 1 and <= LargestColumnOrRowCount
            && rowCount is >= 1 and <= LargestColumnOrRowCount
            && tileCount is >= 0 and <= LargestTileCount
            && kindCount >= 0
            && entityCount >= 0;
        if (!isInRange)
        {
            return false;
        }

        var cellsStart = CookedHeaderBytes + (long)tileCount;
        var entitiesStart = cellsStart + ((long)columnCount * rowCount * sizeof(ushort));
        var namesStart = entitiesStart + ((long)entityCount * CookedEntityBytes);
        return namesStart <= bytes.Length
            && HasShapes(bytes[CookedHeaderBytes..(int)cellsStart])
            && HasTiles(bytes[(int)cellsStart..(int)entitiesStart], tileCount)
            && HasKinds(bytes[(int)entitiesStart..(int)namesStart], kindCount)
            && HasNames(bytes[(int)namesStart..], kindCount);
    }

    private static bool HasShapes(ReadOnlySpan<byte> shapes)
    {
        foreach (var shape in shapes)
        {
            if (shape > (byte)TileShape.GentleRisingLeftHigh)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasTiles(ReadOnlySpan<byte> cells, int tileCount)
    {
        for (var i = 0; i < cells.Length; i += sizeof(ushort))
        {
            if (BinaryPrimitives.ReadUInt16LittleEndian(cells[i..]) > tileCount)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasKinds(ReadOnlySpan<byte> entities, int kindCount)
    {
        for (var i = 0; i < entities.Length; i += CookedEntityBytes)
        {
            var kind = BinaryPrimitives.ReadInt32LittleEndian(entities[i..]);
            if (kind < 0 || kind >= kindCount)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasNames(ReadOnlySpan<byte> names, int count)
    {
        var remaining = names;
        for (var i = 0; i < count; i++)
        {
            if (remaining.Length < sizeof(int))
            {
                return false;
            }

            var nameBytes = BinaryPrimitives.ReadInt32LittleEndian(remaining);
            if (nameBytes < 0 || nameBytes > remaining.Length - sizeof(int))
            {
                return false;
            }

            remaining = remaining[(sizeof(int) + nameBytes)..];
        }

        return remaining.IsEmpty;
    }
}
