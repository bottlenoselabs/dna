// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

public partial struct Map
{
    [UnscopedRef]
    public readonly StringSpan Path => _path;

    internal ulong Hash
    {
        readonly get => _cookedHash;
        set => _cookedHash = value;
    }

    internal ulong RawHash
    {
        readonly get => _rawHash;
        set => _rawHash = value;
    }

    public readonly bool IsSavedAs(ReadOnlySpan<byte> raw)
    {
        return FileHash.Create(raw) == RawHash;
    }

    public void SetSavedAs(ReadOnlySpan<byte> raw)
    {
        RawHash = FileHash.Create(raw);
    }

    public readonly ushort GetSymbol(int tile)
    {
        return _symbols[tile - 1];
    }

    public readonly TileShape GetShapeOfTile(int tile)
    {
        return _shapes[tile - 1];
    }

    [UnscopedRef]
    public readonly StringSpan GetTileName(int tile)
    {
        return GetName(_kindCount + tile - 1);
    }

    public readonly int FindTile(TileShape shape)
    {
        for (var tile = 1; tile <= TileCount; tile++)
        {
            if (GetShapeOfTile(tile) == shape && GetSymbol(tile) != 0)
            {
                return tile;
            }
        }

        return 0;
    }

    public readonly bool Has(int column, int row)
    {
        return column >= 0 && column < _columnCount && row >= 0 && row < _rowCount;
    }

    public void SetTile(
        int column,
        int row,
        int tile)
    {
        _cells[(row * _columnCount) + column] = (ushort)tile;
        EditCount++;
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

    internal readonly bool HasSameSize(in Map other)
    {
        return _columnCount == other._columnCount && _rowCount == other._rowCount && TileCount == other.TileCount;
    }

    internal readonly bool HasSameTiles(in Map other)
    {
        for (var tile = 1; tile <= TileCount; tile++)
        {
            if (GetShapeOfTile(tile) != other.GetShapeOfTile(tile))
            {
                return false;
            }
        }

        return _cells.AsSpan().SequenceEqual(other._cells.AsSpan());
    }

    internal readonly bool HasSameEntities(in Map other)
    {
        if (Entities.Length != other.Entities.Length)
        {
            return false;
        }

        for (var i = 0; i < Entities.Length; i++)
        {
            ref readonly var entity = ref Entities[i];
            ref readonly var otherEntity = ref other.Entities[i];
            if (entity.Position != otherEntity.Position || GetKindName(entity.Kind) != other.GetKindName(otherEntity.Kind))
            {
                return false;
            }
        }

        return true;
    }

    public void SetEntity(int index, in MapEntity entity)
    {
        _entities[index] = entity;
        EditCount++;
    }

    [EndsRef]
    public void InsertEntity(int index, in MapEntity entity)
    {
        ArrayFrozenFunctions.Insert(ref _entities, index, entity);
        EditCount++;
    }

    [EndsRef]
    public void RemoveEntity(int index)
    {
        ArrayFrozenFunctions.RemoveAt(ref _entities, index);
        EditCount++;
    }

    [EndsRef]
    public int AddKind(StringSpan name)
    {
        for (var kind = 0; kind < _kindCount; kind++)
        {
            if (GetKindName(kind) == name)
            {
                return kind;
            }
        }

        ReadOnlySpan<byte> names = _names.AsSpan();
        var tileNamesStart = GetNameStart(_kindCount);
        var addedBytes = sizeof(int) + name.Length;
        var changed = ArrayFrozen.Create<byte>(Memory.Allocator, names.Length + addedBytes);
        var added = changed.AsSpan();
        names[..tileNamesStart].CopyTo(added);
        BinaryPrimitives.WriteInt32LittleEndian(added[tileNamesStart..], name.Length);
        name.AsUtf8().CopyTo(added[(tileNamesStart + sizeof(int))..]);
        names[tileNamesStart..].CopyTo(added[(tileNamesStart + addedBytes)..]);
        _names.Destroy();
        _names = changed;
        return _kindCount++;
    }

    [UnscopedRef]
    private readonly StringSpan GetName(int number)
    {
        ReadOnlySpan<byte> names = _names.AsSpan()[GetNameStart(number)..];
        return names.Slice(sizeof(int), BinaryPrimitives.ReadInt32LittleEndian(names));
    }

    private readonly int GetNameStart(int number)
    {
        ReadOnlySpan<byte> names = _names.AsSpan();
        var start = 0;
        for (var i = 0; i < number; i++)
        {
            start += sizeof(int) + BinaryPrimitives.ReadInt32LittleEndian(names[start..]);
        }

        return start;
    }
}
