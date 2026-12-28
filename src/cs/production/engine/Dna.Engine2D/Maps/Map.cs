// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public partial struct Map
{
    public const int LargestColumnOrRowCount = 4_096;
    public const int LargestTileCount = ushort.MaxValue;

    private const int CookedVersion = LargestColumnOrRowCount + 3;
    private const int CookedHeaderBytes = (6 * sizeof(int)) + sizeof(ulong);
    private const int CookedEntityBytes = sizeof(int) + (2 * sizeof(float));

    private MemoryBlock _cells;
    private MemoryBlock _shapes;
    private ArrayFrozen<MapEntity> _entities;
    private MemoryBlock _symbols;
    private MemoryBlock _names;
    private MemoryBlock _path;
    private ulong _cookedHash;
    private ulong _rawHash;
    private int _columnCount;
    private int _rowCount;
    private int _tileCount;
    private int _kindCount;

    public bool HasUnsavedEdits { readonly get; set; }

    public int ReloadCount { readonly get; internal set; }

    public int EditCount { readonly get; internal set; }

    public readonly bool IsAlive => !_cells.IsEmpty;

    public readonly int ColumnCount => _columnCount;

    public readonly int RowCount => _rowCount;

    public readonly int TileCount => _tileCount;

    [UnscopedRef]
    public readonly ReadOnlySpan<MapEntity> Entities => IsAlive ? _entities.AsSpan() : default;

    public static Result<Map> ReadFromFile(ReadOnlySpan<byte> path)
    {
        var file = Files.Open(FileFolder.Assets, path);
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
        return isInMap ? _cells.AsSpan<ushort>()[(row * _columnCount) + column] : 0;
    }

    public readonly TileShape GetShape(int column, int row)
    {
        var tile = GetTile(column, row);
        return tile == 0 ? TileShape.None : _shapes.AsSpan<TileShape>()[tile - 1];
    }

    public readonly ReadOnlySpan<byte> GetKindName(int kind)
    {
        if (kind < 0 || kind >= _kindCount)
        {
            Checks.Fail("A map has {0} kinds of entities, from 0, and {1} isn't one."u8, _kindCount, kind);
            return default;
        }

        return GetName(kind);
    }

    [EndsRef]
    public void Destroy()
    {
        Memory.Allocator.Free(_path);
        Memory.Allocator.Free(_names);
        Memory.Allocator.Free(_symbols);
        _entities.Destroy();
        Memory.Allocator.Free(_shapes);
        Memory.Allocator.Free(_cells);
        this = default;
    }

    private static Result<Map> CreateFromCooked(ReadOnlySpan<byte> path, MemoryBlock cooked)
    {
        ReadOnlySpan<byte> bytes = cooked.Bytes;
        var cookedHash = FileHash.Create(bytes);
        var columnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var rowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var tileCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var kindCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var entityCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[20..]);
        var rawHash = BinaryPrimitives.ReadUInt64LittleEndian(bytes[24..]);
        var cellCount = columnCount * rowCount;
        var cookedShapes = bytes.Slice(CookedHeaderBytes, tileCount);
        var cookedCells = bytes.Slice(CookedHeaderBytes + tileCount, cellCount * sizeof(ushort));
        var symbolsStart = CookedHeaderBytes + tileCount + cookedCells.Length;
        var cookedSymbols = bytes.Slice(symbolsStart, tileCount * sizeof(ushort));
        var entitiesStart = symbolsStart + cookedSymbols.Length;
        var cookedEntities = bytes.Slice(entitiesStart, entityCount * CookedEntityBytes);
        var cookedNames = bytes[(entitiesStart + cookedEntities.Length)..];

        var cellsBlock = Memory.Allocator.Allocate<ushort>(cellCount);
        var cells = cellsBlock.AsSpan<ushort>();
        for (var i = 0; i < cellCount; i++)
        {
            cells[i] = BinaryPrimitives.ReadUInt16LittleEndian(cookedCells[(i * sizeof(ushort))..]);
        }

        var shapesBlock = Memory.Allocator.Allocate<TileShape>(Math.Max(tileCount, 1));
        var shapes = shapesBlock.AsSpan<TileShape>();
        for (var i = 0; i < tileCount; i++)
        {
            shapes[i] = (TileShape)cookedShapes[i];
        }

        var symbolsBlock = Memory.Allocator.Allocate<ushort>(Math.Max(tileCount, 1));
        var symbols = symbolsBlock.AsSpan<ushort>();
        for (var i = 0; i < tileCount; i++)
        {
            symbols[i] = BinaryPrimitives.ReadUInt16LittleEndian(cookedSymbols[(i * sizeof(ushort))..]);
        }

        var entities = ArrayFrozen.Create<MapEntity>(Memory.Allocator, entityCount);
        for (var i = 0; i < entityCount; i++)
        {
            entities[i] = ReadEntity(cookedEntities[(i * CookedEntityBytes)..]);
        }

        var namesBlock = Memory.Allocator.Allocate<byte>(Math.Max(cookedNames.Length, 1));
        cookedNames.CopyTo(namesBlock.Bytes);
        var pathBlock = Memory.Allocator.Allocate<byte>(path.Length);
        path.CopyTo(pathBlock.Bytes);
        Memory.Allocator.Free(cooked);
        return new Map
        {
            _cells = cellsBlock,
            _shapes = shapesBlock,
            _entities = entities,
            _symbols = symbolsBlock,
            _names = namesBlock,
            _path = pathBlock,
            _cookedHash = cookedHash,
            _rawHash = rawHash,
            _columnCount = columnCount,
            _rowCount = rowCount,
            _tileCount = tileCount,
            _kindCount = kindCount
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
        var symbolsStart = cellsStart + ((long)columnCount * rowCount * sizeof(ushort));
        var entitiesStart = symbolsStart + ((long)tileCount * sizeof(ushort));
        var namesStart = entitiesStart + ((long)entityCount * CookedEntityBytes);
        return namesStart <= bytes.Length
            && HasShapes(bytes[CookedHeaderBytes..(int)cellsStart])
            && HasTiles(bytes[(int)cellsStart..(int)symbolsStart], tileCount)
            && HasKinds(bytes[(int)entitiesStart..(int)namesStart], kindCount)
            && HasNames(bytes[(int)namesStart..], (long)kindCount + tileCount);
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

    private static bool HasNames(ReadOnlySpan<byte> names, long count)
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
