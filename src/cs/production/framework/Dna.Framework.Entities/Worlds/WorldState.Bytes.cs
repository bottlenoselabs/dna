// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct WorldState
{
    private const int NoRow = -1;
    private const int NotListed = -1;

    public int CountBytes()
    {
        if (!CheckCanCopy())
        {
            return 0;
        }

        var singletons = FindSavedSingletons();
        var components = FindWrittenComponents(singletons);
        return (int)Math.Min(CountBytes(CreateHeader(components, singletons), singletons), int.MaxValue);
    }

    public void Write(ArrayBounded<byte> bytes)
    {
        if (!CheckCanCopy())
        {
            return;
        }

        var singletons = FindSavedSingletons();
        var components = FindWrittenComponents(singletons);
        var header = CreateHeader(components, singletons);
        var start = bytes.Count;
        var byteCount = CountBytes(header, singletons);
        if (byteCount > bytes.Capacity - start)
        {
            Checks.Fail("A world of {0} bytes was written to an array with room for {1}: make the array with world.CountBytes()."u8, byteCount, bytes.Capacity - start);
            return;
        }

        Write(bytes, header);
        WriteTypes(bytes, components, singletons);
        foreach (ref readonly var record in _records.AsSpan())
        {
            Write(bytes, record.Generation);
        }

        foreach (ref readonly var table in _tables.AsSpan())
        {
            WriteTable(bytes, table, components);
        }

        for (var slot = _firstFree; slot != 0; slot = _records[slot].NextFree)
        {
            Write(bytes, slot);
        }

        for (var component = FindNext(singletons, 0); component >= 0; component = FindNext(singletons, component + 1))
        {
            ReadDescriber(component).Write((nint)_singletons[component].Address, 1, Self, bytes);
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            system.Code.Describer.Write((nint)system.Data.Address, 1, Self, bytes);
        }

        WriteHash(bytes.AsSpan()[start..]);
    }

    private readonly EntityMask FindWrittenComponents(in EntityMask singletons)
    {
        var components = singletons;
        foreach (ref readonly var table in _tables.AsSpan())
        {
            components.AddAll(table.Mask);
        }

        return components;
    }

    private readonly WorldBytesHeader CreateHeader(in EntityMask components, in EntityMask singletons)
    {
        return new WorldBytesHeader
        {
            Format = WorldBytesHeader.DnaWorld,
            ProgressCount = _progressCount,
            TypeCount = components.CountShared(components),
            SystemCount = _systems.Count,
            SingletonCount = singletons.CountShared(singletons),
            RecordCount = _records.Count,
            TableCount = _tables.Count,
            FreeCount = _records.Count - 1 - _count
        };
    }

    private readonly long CountBytes(in WorldBytesHeader header, in EntityMask singletons)
    {
        var typeCount = header.TypeCount + header.SystemCount;
        var numberCount = header.SingletonCount + (long)header.RecordCount + header.FreeCount;
        var count = sizeof(WorldBytesHeader) + (typeCount * (long)sizeof(WorldBytesType)) + (numberCount * sizeof(int));
        foreach (ref readonly var table in _tables.AsSpan())
        {
            count += CountBytes(table);
        }

        for (var component = FindNext(singletons, 0); component >= 0; component = FindNext(singletons, component + 1))
        {
            count += ReadDescriber(component).StateBytes;
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            count += system.Code.Describer.StateBytes;
        }

        return count;
    }

    private readonly long CountBytes(in EntityTableState table)
    {
        var rowBytes = (long)sizeof(int);
        foreach (ref readonly var column in table.Columns.AsSpan<EntityTableColumn>())
        {
            rowBytes += EntityComponents.IsRelationship(column.Component) ? sizeof(int) + sizeof(uint) : ReadDescriber(column.Component).StateBytes;
        }

        return sizeof(WorldBytesTable) + (table.Mask.CountShared(table.Mask) * (long)sizeof(int)) + (table.Count * rowBytes);
    }

    private static void Write<T>(
        ArrayBounded<byte> bytes,
        in T value)
        where T : unmanaged
    {
        unsafe
        {
            _ = bytes.AddRange(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
        }
    }

    [EndsRef]
    public Result Read(ReadOnlySpan<byte> bytes)
    {
        if (!CheckCanCopy())
        {
            return new Error(ErrorCode.NotSupported, "A world can't be read while its systems or a job run."u8);
        }

        var reader = new BytesReader(bytes);
        var header = reader.Read<WorldBytesHeader>();
        if (reader.IsPastEnd || header.Format != WorldBytesHeader.DnaWorld)
        {
            return new Error(ErrorCode.WrongVersion, "The bytes aren't a world, or another version of DNA wrote them."u8);
        }

        if (header.Hash != BytesHash.Add(BytesHash.Empty, reader.Rest) || header.TypeCount is < 0 or > World.MaximumComponentCount || header.SingletonCount < 0 || header.SingletonCount > header.TypeCount)
        {
            return CreateDamagedError();
        }

        var types = default(WorldBytesTypes);
        var components = types[..header.TypeCount];
        var typesRead = ReadTypes(ref reader, components);
        if (typesRead.IsError)
        {
            return typesRead.Error;
        }

        var systemsRead = ReadSystemTypes(ref reader, header.SystemCount);
        if (systemsRead.IsError)
        {
            return systemsRead.Error;
        }

        var singletonTypes = default(WorldBytesTypes);
        var singletons = singletonTypes[..header.SingletonCount];
        if (!TryReadSingletonTypes(ref reader, components, singletons))
        {
            return CreateDamagedError();
        }

        var before = new WorldTables
        {
            Records = _records,
            Tables = _tables,
            FirstFree = _firstFree
        };
        _records = ArrayDynamic.Create<EntityRecord>(_allocator);
        _tables = ArrayDynamic.Create<EntityTableState>(_allocator);
        if (!TryReadEntities(ref reader, header, components, before) || reader.Rest.Length != CountBytesOfData(singletons))
        {
            DestroyTables(_tables);
            _records.Destroy();
            _records = before.Records;
            _tables = before.Tables;
            _firstFree = before.FirstFree;
            FindTablesOfQueries();
            return CreateDamagedError();
        }

        DestroyTables(before.Tables);
        before.Records.Destroy();
        FindTablesOfQueries();
        _count = _records.Count - 1 - header.FreeCount;
        _progressCount = header.ProgressCount;
        RemoveSingletonsExcept(singletons);
        ReadSingletons(ref reader, singletons);
        foreach (ref readonly var system in _systems.AsSpan())
        {
            system.Code.Describer.Read(
                reader.Read(system.Code.Describer.StateBytes),
                (nint)system.Data.Address,
                1,
                Self);
        }

        return Result.Success;
    }

    private static Error CreateDamagedError()
    {
        return new Error(ErrorCode.NotParsed, "The bytes of the world are damaged, or there's no memory left for it."u8);
    }

    private static int FindNext(in EntityMask mask, int first)
    {
        return first < World.MaximumComponentCount ? mask.FindShared(mask, first) : -1;
    }

    private static void WriteHash(Span<byte> bytes)
    {
        unsafe
        {
            var header = MemoryMarshal.Read<WorldBytesHeader>(bytes);
            header.Hash = BytesHash.Add(BytesHash.Empty, bytes[sizeof(WorldBytesHeader)..]);
            MemoryMarshal.Write(bytes, header);
        }
    }

    private readonly void WriteTypes(
        ArrayBounded<byte> bytes,
        in EntityMask components,
        in EntityMask singletons)
    {
        for (var component = FindNext(components, 0); component >= 0; component = FindNext(components, component + 1))
        {
            ref readonly var describer = ref ReadDescriber(component);
            _ = describer.CheckNamed();
            Write(bytes, new WorldBytesType(EntityComponents.GetNameHash(component), describer.StateLayoutHash));
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            _ = system.Code.Describer.CheckNamed();
            Write(bytes, new WorldBytesType(system.Code.NameHash, system.Code.Describer.StateLayoutHash));
        }

        for (var component = FindNext(singletons, 0); component >= 0; component = FindNext(singletons, component + 1))
        {
            Write(bytes, components.CountSharedBelow(components, component));
        }
    }

    private readonly void WriteTable(
        ArrayBounded<byte> bytes,
        in EntityTableState table,
        in EntityMask components)
    {
        var written = new WorldBytesTable
        {
            ComponentCount = table.Mask.CountShared(table.Mask),
            RowCount = table.Count
        };
        Write(bytes, written);
        for (var component = FindNext(table.Mask, 0); component >= 0; component = FindNext(table.Mask, component + 1))
        {
            Write(bytes, components.CountSharedBelow(components, component));
        }

        foreach (ref readonly var entity in table.Entities.Block.AsSpan<Entity>()[..table.Count])
        {
            Write(bytes, entity.Slot);
        }

        foreach (ref readonly var column in table.Columns.AsSpan<EntityTableColumn>())
        {
            if (EntityComponents.IsRelationship(column.Component))
            {
                WriteTargets(bytes, column.Memory.Block.AsSpan<Entity>()[..table.Count]);
            }
            else
            {
                ReadDescriber(column.Component).Write((nint)column.Memory.Block.Address, table.Count, Self, bytes);
            }
        }
    }

    private static void WriteTargets(ArrayBounded<byte> bytes, ReadOnlySpan<Entity> targets)
    {
        foreach (ref readonly var target in targets)
        {
            Write(bytes, target.Slot);
            Write(bytes, target.Generation);
        }
    }

    private readonly Result ReadTypes(ref BytesReader reader, scoped Span<int> components)
    {
        for (var type = 0; type < components.Length; type++)
        {
            var read = reader.Read<WorldBytesType>();
            if (reader.IsPastEnd)
            {
                return CreateDamagedError();
            }

            var component = EntityComponents.Find(read.NameHash);
            if (component < 0 || ReadDescriber(component).NameFunction == null)
            {
                return new Error(ErrorCode.WrongVersion, "The world has a component that this game doesn't have: another version of the game wrote it."u8);
            }

            ref readonly var describer = ref ReadDescriber(component);
            if (describer.StateLayoutHash != read.StateLayoutHash)
            {
                return Error.Create(ErrorCode.WrongVersion, "The world's '{0}' has other fields than this game's: another version of the game wrote it."u8, new StringInline(describer.GetName()));
            }

            components[type] = component;
        }

        return Result.Success;
    }

    private readonly Result ReadSystemTypes(ref BytesReader reader, int count)
    {
        var isSame = count == _systems.Count;
        foreach (ref readonly var system in _systems.AsSpan())
        {
            var read = reader.Read<WorldBytesType>();
            isSame &= read.NameHash == system.Code.NameHash && read.StateLayoutHash == system.Code.Describer.StateLayoutHash;
        }

        return isSame ? Result.Success : new Error(ErrorCode.WrongVersion, "The world has other systems than the one that reads it: another version of the game wrote it, or it's another kind of world."u8);
    }

    private readonly bool TryReadSingletonTypes(
        ref BytesReader reader,
        scoped ReadOnlySpan<int> components,
        scoped Span<int> singletons)
    {
        var known = default(EntityMask);
        for (var i = 0; i < singletons.Length; i++)
        {
            var type = reader.Read<int>();
            if (reader.IsPastEnd || type < 0 || type >= components.Length)
            {
                return false;
            }

            var component = components[type];
            var isSingleton = ReadDescriber(component).IsState && !EntityComponents.IsTag(component) && !EntityComponents.IsRelationship(component);
            if (!isSingleton || known.Has(component))
            {
                return false;
            }

            known.Add(component);
            singletons[i] = component;
        }

        return true;
    }

    private readonly long CountBytesOfData(ReadOnlySpan<int> singletons)
    {
        var count = 0L;
        foreach (var component in singletons)
        {
            count += ReadDescriber(component).StateBytes;
        }

        foreach (ref readonly var system in _systems.AsSpan())
        {
            count += system.Code.Describer.StateBytes;
        }

        return count;
    }

    [EndsRef]
    private bool TryReadEntities(
        ref BytesReader reader,
        in WorldBytesHeader header,
        scoped ReadOnlySpan<int> components,
        in WorldTables before)
    {
        if (!_records.IsAlive || !_tables.IsAlive || header.TableCount < 1 || !TryReadRecords(ref reader, header.RecordCount))
        {
            return false;
        }

        var changeCount = 0U;
        foreach (ref readonly var table in before.Tables.AsSpan())
        {
            changeCount = Math.Max(changeCount, table.ChangeCount);
        }

        var rowCount = 0L;
        for (var table = 0; table < header.TableCount; table++)
        {
            if (!TryReadTable(ref reader, table, components, before))
            {
                return false;
            }

            _tables[table].ChangeCount = changeCount + 1;
            rowCount += _tables[table].Count;
        }

        var isEachSlotUsed = rowCount + header.FreeCount == _records.Count - 1;
        return isEachSlotUsed && TryCountSources() && TryReadFree(ref reader, header.FreeCount);
    }

    private readonly bool TryReadRecords(ref BytesReader reader, int count)
    {
        var generations = ReadNumbers<uint>(ref reader, count);
        if (generations.IsEmpty || !_records.Add(default))
        {
            return false;
        }

        foreach (var generation in generations[1..])
        {
            var record = new EntityRecord
            {
                Row = NoRow,
                Generation = generation,
                NextFree = NotListed
            };
            if (!_records.Add(record))
            {
                return false;
            }
        }

        return true;
    }

    [EndsRef]
    private bool TryReadTable(
        ref BytesReader reader,
        int table,
        scoped ReadOnlySpan<int> components,
        in WorldTables before)
    {
        return TryAddTable(reader, table, components) && TryFillTable(ref reader, table, components, before);
    }

    [EndsRef]
    private bool TryAddTable(
        BytesReader reader,
        int table,
        scoped ReadOnlySpan<int> components)
    {
        var read = reader.Read<WorldBytesTable>();
        var types = ReadNumbers<int>(ref reader, read.ComponentCount);
        _ = ReadNumbers<int>(ref reader, read.RowCount);
        if (reader.IsPastEnd || !TryFindMask(types, components, out var mask) || mask.IsEmpty != (table == 0) || GetTable(mask) != table)
        {
            return false;
        }

        ref var added = ref _tables[table];
        while (added.Capacity < read.RowCount)
        {
            if (!Grow(ref added))
            {
                return false;
            }
        }

        added.Count = read.RowCount;
        return true;
    }

    private readonly bool TryFillTable(
        ref BytesReader reader,
        int table,
        scoped ReadOnlySpan<int> components,
        in WorldTables before)
    {
        var read = reader.Read<WorldBytesTable>();
        var types = ReadNumbers<int>(ref reader, read.ComponentCount);
        var slots = ReadNumbers<int>(ref reader, read.RowCount);
        if (!TryPlace(slots, table))
        {
            return false;
        }

        foreach (var type in types)
        {
            var component = components[type];
            if (!EntityComponents.IsTag(component) && !TryReadColumn(ref reader, _tables[table], component, before))
            {
                return false;
            }
        }

        return true;
    }

    private static ReadOnlySpan<T> ReadNumbers<T>(ref BytesReader reader, int count)
        where T : unmanaged
    {
        unsafe
        {
            return MemoryMarshal.Cast<byte, T>(reader.Read(count * (long)sizeof(T)));
        }
    }

    private static bool TryFindMask(
        ReadOnlySpan<int> types,
        ReadOnlySpan<int> components,
        out EntityMask mask)
    {
        mask = default;
        foreach (var type in types)
        {
            if (type < 0 || type >= components.Length || mask.Has(components[type]))
            {
                return false;
            }

            mask.Add(components[type]);
        }

        return true;
    }

    private readonly bool TryPlace(ReadOnlySpan<int> slots, int table)
    {
        var entities = _tables[table].Entities.Block.AsSpan<Entity>();
        for (var row = 0; row < slots.Length; row++)
        {
            var slot = slots[row];
            if (slot < 1 || slot >= _records.Count || _records[slot].Row != NoRow)
            {
                return false;
            }

            ref var record = ref _records[slot];
            record.Table = table;
            record.Row = row;
            record.NextFree = 0;
            entities[row] = new Entity(Self, slot, record.Generation);
        }

        return true;
    }

    private readonly bool TryReadColumn(
        ref BytesReader reader,
        in EntityTableState table,
        int component,
        in WorldTables before)
    {
        ref readonly var block = ref ReadColumnBlock(table, component);
        if (EntityComponents.IsRelationship(component))
        {
            return TryReadTargets(ref reader, block.AsSpan<Entity>()[..table.Count]);
        }

        ref readonly var describer = ref ReadDescriber(component);
        var sizeBytes = EntityComponents.GetSize(component);
        if (describer.StateBytes != sizeBytes)
        {
            KeepRows(table, component, sizeBytes, before);
        }

        var bytes = reader.Read(table.Count * (long)describer.StateBytes);
        if (reader.IsPastEnd)
        {
            return false;
        }

        describer.Read(
            bytes,
            (nint)block.Address,
            table.Count,
            Self);
        return true;
    }

    private static void KeepRows(
        in EntityTableState table,
        int component,
        int sizeBytes,
        in WorldTables before)
    {
        var rows = ReadColumnBlock(table, component).Bytes;
        var entities = table.Entities.Block.AsSpan<Entity>()[..table.Count];
        rows[..(entities.Length * sizeBytes)].Clear();
        for (var row = 0; row < entities.Length; row++)
        {
            var slot = entities[row].Slot;
            if (slot >= before.Records.Count)
            {
                continue;
            }

            ref readonly var record = ref before.Records[slot];
            if (record.Row < 0 || record.Generation != entities[row].Generation)
            {
                continue;
            }

            ref readonly var tableBefore = ref before.Tables[record.Table];
            if (tableBefore.Mask.Has(component))
            {
                ReadColumnBlock(tableBefore, component).Bytes.Slice(record.Row * sizeBytes, sizeBytes).CopyTo(rows[(row * sizeBytes)..]);
            }
        }
    }

    private readonly bool TryReadTargets(ref BytesReader reader, Span<Entity> targets)
    {
        for (var row = 0; row < targets.Length; row++)
        {
            var slot = reader.Read<int>();
            var generation = reader.Read<uint>();
            targets[row] = slot == 0 ? default : new Entity(Self, slot, generation);
        }

        return !reader.IsPastEnd;
    }

    private readonly bool TryCountSources()
    {
        ref readonly var relationshipMask = ref EntityComponents.RelationshipMask;
        foreach (ref readonly var table in _tables.AsSpan())
        {
            var entities = table.Entities.Block.AsSpan<Entity>()[..table.Count];
            foreach (ref readonly var column in table.Columns.AsSpan<EntityTableColumn>())
            {
                if (!relationshipMask.Has(column.Component))
                {
                    continue;
                }

                var targets = column.Memory.Block.AsSpan<Entity>()[..table.Count];
                for (var row = 0; row < targets.Length; row++)
                {
                    if (targets[row].IsNone)
                    {
                        continue;
                    }

                    if (!Contains(targets[row]) || targets[row] == entities[row])
                    {
                        return false;
                    }

                    _records[targets[row].Slot].SourceCount++;
                }
            }
        }

        return true;
    }

    private bool TryReadFree(ref BytesReader reader, int count)
    {
        var slots = ReadNumbers<int>(ref reader, count);
        if (reader.IsPastEnd)
        {
            return false;
        }

        var next = 0;
        for (var i = slots.Length - 1; i >= 0; i--)
        {
            var slot = slots[i];
            if (slot < 1 || slot >= _records.Count || _records[slot].NextFree != NotListed)
            {
                return false;
            }

            _records[slot].NextFree = next;
            next = slot;
        }

        _firstFree = next;
        return true;
    }

    private void RemoveSingletonsExcept(ReadOnlySpan<int> singletons)
    {
        for (var component = 0; component < World.MaximumComponentCount; component++)
        {
            if (ReadDescriber(component).IsState && !singletons.Contains(component))
            {
                ref var block = ref _singletons[component];
                _allocator.Free(block);
                block = default;
            }
        }
    }

    private void ReadSingletons(ref BytesReader reader, scoped ReadOnlySpan<int> singletons)
    {
        foreach (var component in singletons)
        {
            ref readonly var describer = ref ReadDescriber(component);
            ref var block = ref _singletons[component];
            if (block.IsEmpty)
            {
                block = _allocator.Allocate(Math.Max(EntityComponents.GetSize(component), 1));
            }

            describer.Read(
                reader.Read(describer.StateBytes),
                (nint)block.Address,
                1,
                Self);
        }
    }

    private readonly void DestroyTables(ArrayDynamic<EntityTableState> tables)
    {
        if (!tables.IsAlive)
        {
            return;
        }

        foreach (ref var table in tables.AsSpan())
        {
            FreeTable(ref table);
        }

        tables.Destroy();
    }
}
