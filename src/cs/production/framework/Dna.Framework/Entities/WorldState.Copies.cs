// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct WorldState
{
    public void Save(ArrayDynamic<byte> copy)
    {
        if (!CheckCanCopy())
        {
            return;
        }

        copy.Clear();
        var header = new WorldCopyHeader
        {
            World = _allocator.Id,
            ProgressCount = _progressCount,
            FirstFree = _firstFree,
            EntityCount = _count,
            RecordCount = _records.Count,
            TableCount = _tables.Count,
            SystemCount = _systems.Count,
            Singletons = FindSavedSingletons()
        };
        Write(copy, header);
        unsafe
        {
            _ = copy.AddRange(MemoryMarshal.AsBytes(_records.AsSpan()));
        }

        foreach (ref readonly var table in _tables.AsSpan())
        {
            SaveTable(copy, table);
        }

        for (var component = 0; component < World.MaximumComponentCount; component++)
        {
            if (header.Singletons.Has(component))
            {
                _ = copy.AddRange(_singletons[component].Bytes);
            }
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            _ = system.Describer.CheckNamed();
            _ = copy.AddRange(system.Data.Bytes);
        }
    }

    [EndsRef]
    public void Restore(ReadOnlySpan<byte> copy)
    {
        if (!CheckCanCopy())
        {
            return;
        }

        if (copy.IsEmpty)
        {
            Checks.Fail("A world was restored from a copy that no world was saved to."u8);
            return;
        }

        var reader = new WorldBytesReader(copy);
        var header = reader.Read<WorldCopyHeader>();
        if (header.World != _allocator.Id)
        {
            Checks.Fail("A world was restored from a copy of another world."u8);
            return;
        }

        if (header.SystemCount != _systems.Count)
        {
            Checks.Fail("A world was restored from a copy that was saved before a system was added to it."u8);
            return;
        }

        _progressCount = header.ProgressCount;
        _firstFree = header.FirstFree;
        _count = header.EntityCount;
        RestoreRecords(ref reader, header.RecordCount);
        RestoreTables(ref reader, header.TableCount);
        RestoreSingletons(ref reader, header.Singletons);
        foreach (ref readonly var system in _systems.AsSpan())
        {
            RestoreData(system.Describer, reader.Read(system.Data.Length), system.Data);
        }
    }

    internal readonly bool IsIn(ReadOnlySpan<byte> copy)
    {
        return !copy.IsEmpty && new WorldBytesReader(copy).Read<WorldCopyHeader>().World == _allocator.Id;
    }

    private bool CheckCanCopy()
    {
        if (_isProgressing || IsDeferring || Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("A world was saved or restored while its systems or a job ran: do it between two progresses."u8);
            return false;
        }

        return true;
    }

    private readonly EntityMask FindSavedSingletons()
    {
        var saved = default(EntityMask);
        for (var component = 0; component < World.MaximumComponentCount; component++)
        {
            if (HasSingleton(component) && ReadDescriber(component).CheckNamed() && ReadDescriber(component).IsState)
            {
                saved.Add(component);
            }
        }

        return saved;
    }

    private static void SaveTable(
        ArrayDynamic<byte> copy,
        in EntityTableState table)
    {
        var saved = new WorldCopyTable
        {
            Mask = table.Mask,
            RowCount = table.Count
        };
        Write(copy, saved);
        _ = copy.AddRange(GetSavedEntities(table));
        foreach (ref readonly var column in table.Columns.AsSpan<EntityTableColumn>())
        {
            _ = copy.AddRange(column.Memory.Block.Bytes[..(table.Count * column.Size)]);
        }
    }

    private static void Write<T>(
        ArrayDynamic<byte> copy,
        in T value)
        where T : unmanaged
    {
        unsafe
        {
            _ = copy.AddRange(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
        }
    }

    [EndsRef]
    private readonly void RestoreRecords(
        ref WorldBytesReader reader,
        int count)
    {
        while (_records.Count > count)
        {
            _records.RemoveAt(_records.Count - 1);
        }

        while (_records.Count < count && _records.Add(default))
        {
        }

        unsafe
        {
            var records = MemoryMarshal.AsBytes(_records.AsSpan());
            reader.Read(records.Length).CopyTo(records);
        }
    }

    [EndsRef]
    private void RestoreTables(
        ref WorldBytesReader reader,
        int count)
    {
        for (var table = 0; table < count; table++)
        {
            var saved = reader.Read<WorldCopyTable>();
            if (table >= _tables.Count || !_tables[table].Mask.IsSameAs(saved.Mask))
            {
                RemoveTablesFrom(table);
                _ = GetTable(saved.Mask);
            }

            RestoreTable(ref reader, table, saved.RowCount);
        }

        RemoveTablesFrom(count);
    }

    [EndsRef]
    private void RestoreTable(
        ref WorldBytesReader reader,
        int table,
        int rowCount)
    {
        ref var restored = ref _tables[table];
        while (restored.Capacity < rowCount)
        {
            if (!Grow(ref restored))
            {
                return;
            }
        }

        restored.Count = rowCount;
        restored.ChangeCount++;
        var entities = GetSavedEntities(restored);
        reader.Read(entities.Length).CopyTo(entities);
        foreach (ref readonly var column in restored.Columns.AsSpan<EntityTableColumn>())
        {
            var length = rowCount * column.Size;
            reader.Read(length).CopyTo(column.Memory.Block.Bytes);
        }
    }

    private static Span<byte> GetSavedEntities(in EntityTableState table)
    {
        return table.Entities.Block.Bytes[..(table.Count * sizeof(Entity))];
    }

    [EndsRef]
    private void RemoveTablesFrom(int first)
    {
        if (first >= _tables.Count)
        {
            return;
        }

        while (_tables.Count > first)
        {
            var last = _tables.Count - 1;
            FreeTable(ref _tables[last]);
            _tables.RemoveAt(last);
        }

        FindTablesOfQueries();
    }

    private readonly void FindTablesOfQueries()
    {
        _moves.Clear();
        _queryTables.Clear();
        foreach (ref var query in _queries.AsSpan())
        {
            AddTablesOfQuery(ref query);
        }
    }

    private void RestoreSingletons(
        ref WorldBytesReader reader,
        in EntityMask saved)
    {
        for (var component = 0; component < World.MaximumComponentCount; component++)
        {
            ref readonly var describer = ref ReadDescriber(component);
            ref var block = ref _singletons[component];
            if (!saved.Has(component))
            {
                if (describer.IsState)
                {
                    _allocator.Free(block);
                    block = default;
                }

                continue;
            }

            var length = Math.Max(EntityComponents.GetSize(component), 1);
            if (block.IsEmpty)
            {
                block = _allocator.Allocate(length);
            }

            RestoreData(describer, reader.Read(length), block);
        }
    }

    private static void RestoreData(
        in EntityTypeFunctions describer,
        ReadOnlySpan<byte> saved,
        in MemoryBlock data)
    {
        unsafe
        {
            fixed (byte* address = saved)
            {
                describer.Restore((nint)address, (nint)data.Address);
            }
        }
    }
}
