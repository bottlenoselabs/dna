// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
public struct Map
{
    public const int LargestColumnOrRowCount = 4_096;
    public const int LargestTileCount = ushort.MaxValue;

    private const int CookedHeaderBytes = 5 * sizeof(int);
    private const int CookedEntityBytes = sizeof(int) + (2 * sizeof(float));

    private MemoryBlock _cells;
    private MemoryBlock _shapes;
    private MemoryBlock _entities;
    private MemoryBlock _kindNames;
    private int _columnCount;
    private int _rowCount;
    private int _tileCount;
    private int _kindCount;
    private int _entityCount;

    public readonly bool IsAlive => !_cells.IsEmpty;

    public readonly int ColumnCount => _columnCount;

    public readonly int RowCount => _rowCount;

    public readonly int TileCount => _tileCount;

    public readonly ReadOnlySpan<MapEntity> Entities => IsAlive ? _entities.AsSpan<MapEntity>()[.._entityCount] : default;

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

        return CreateFromCooked(block);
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

        ReadOnlySpan<byte> names = _kindNames.Bytes;
        for (var i = 0; i < kind; i++)
        {
            names = names[(sizeof(int) + BinaryPrimitives.ReadInt32LittleEndian(names))..];
        }

        return names.Slice(sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(names));
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_kindNames);
        Memory.Allocator.Free(_entities);
        Memory.Allocator.Free(_shapes);
        Memory.Allocator.Free(_cells);
        this = default;
    }

    private static Result<Map> CreateFromCooked(MemoryBlock cooked)
    {
        ReadOnlySpan<byte> bytes = cooked.Bytes;
        var columnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var rowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var tileCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var kindCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var entityCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
        var cellCount = columnCount * rowCount;
        var cookedShapes = bytes.Slice(CookedHeaderBytes, tileCount);
        var cookedCells = bytes.Slice(CookedHeaderBytes + tileCount, cellCount * sizeof(ushort));
        var cookedEntities = bytes.Slice(CookedHeaderBytes + tileCount + cookedCells.Length, entityCount * CookedEntityBytes);
        var cookedNames = bytes[(CookedHeaderBytes + tileCount + cookedCells.Length + cookedEntities.Length)..];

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

        var entitiesBlock = Memory.Allocator.Allocate<MapEntity>(Math.Max(entityCount, 1));
        var entities = entitiesBlock.AsSpan<MapEntity>();
        for (var i = 0; i < entityCount; i++)
        {
            entities[i] = ReadEntity(cookedEntities[(i * CookedEntityBytes)..]);
        }

        var namesBlock = Memory.Allocator.Allocate<byte>(Math.Max(cookedNames.Length, 1));
        cookedNames.CopyTo(namesBlock.Bytes);
        Memory.Allocator.Free(cooked);
        return new Map
        {
            _cells = cellsBlock,
            _shapes = shapesBlock,
            _entities = entitiesBlock,
            _kindNames = namesBlock,
            _columnCount = columnCount,
            _rowCount = rowCount,
            _tileCount = tileCount,
            _kindCount = kindCount,
            _entityCount = entityCount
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
        if (bytes.Length < CookedHeaderBytes)
        {
            return false;
        }

        var columnCount = BinaryPrimitives.ReadInt32LittleEndian(bytes);
        var rowCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var tileCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]);
        var kindCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[12..]);
        var entityCount = BinaryPrimitives.ReadInt32LittleEndian(bytes[16..]);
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
