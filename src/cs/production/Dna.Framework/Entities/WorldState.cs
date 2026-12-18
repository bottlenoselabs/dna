// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct WorldState
{
    private const int FirstRecordCapacity = 256;
    private const int FirstTableCapacity = 16;
    private const int FirstRowCapacity = 16;

    public MemoryBlock Header;

    private MemoryAllocator _allocator;
    private ArrayDynamic<EntityRecord> _records;
    private ArrayDynamic<EntityTableState> _tables;
    private ArrayDynamic<int> _componentSizes;
    private ulong _dataMask;
    private int _firstFree;
    private int _count;
    private int _unfinishedBatchCount;

    public readonly int Count => _count;

    public readonly int ComponentCount => _componentSizes.Count;

    public bool Initialize(
        MemoryAllocator allocator,
        in MemoryBlock header)
    {
        Header = header;
        _allocator = allocator;
        _records = ArrayDynamic.Create<EntityRecord>(_allocator, FirstRecordCapacity);
        _tables = ArrayDynamic.Create<EntityTableState>(_allocator, FirstTableCapacity);
        _componentSizes = ArrayDynamic.Create<int>(_allocator, World.MaximumComponentCount);
        _dataMask = 0;
        _firstFree = 0;
        _count = 0;
        _unfinishedBatchCount = 0;
        return _records.IsAlive && _tables.IsAlive && _componentSizes.IsAlive && _records.Add(default) && GetTable(0) == 0;
    }

    public void Destroy()
    {
        if (Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("A world was destroyed while a job ran on its entities: wait for the job first."u8);
        }

        if (_tables.IsAlive)
        {
            foreach (ref readonly var table in _tables.AsSpan())
            {
                FreeTable(table);
            }
        }

        _componentSizes.Destroy();
        _tables.Destroy();
        _records.Destroy();
        _componentSizes = default;
        _dataMask = 0;
        _tables = default;
        _records = default;
        _allocator = default;
        Header = default;
        _firstFree = 0;
        _count = 0;
        _unfinishedBatchCount = 0;
    }

    public EntityComponent<T> RegisterComponent<T>()
        where T : unmanaged
    {
        var index = Register(sizeof(T));
        if (index < 0)
        {
            return default;
        }

        _dataMask |= 1UL << index;
        return new EntityComponent<T>(index);
    }

    public EntityTag RegisterTag()
    {
        var index = Register(0);
        return index < 0 ? default : new EntityTag(index);
    }

    public Entity CreateEntity()
    {
        if (!CanChange())
        {
            return default;
        }

        return CreateIn(0);
    }

    public Entity CreateEntity<T>(
        EntityComponent<T> component,
        in T value)
        where T : unmanaged
    {
        if (!CanChange() || !CheckComponent(component.Bit))
        {
            return default;
        }

        var table = GetTable(component.Bit);
        var entity = table < 0 ? default : CreateIn(table);
        if (!entity.IsNone)
        {
            Get(entity, component) = value;
        }

        return entity;
    }

    public Entity CreateEntity<T1, T2>(
        EntityComponent<T1> first,
        in T1 firstValue,
        EntityComponent<T2> second,
        in T2 secondValue)
        where T1 : unmanaged
        where T2 : unmanaged
    {
        if (!CanChange() || !CheckComponent(first.Bit) || !CheckComponent(second.Bit))
        {
            return default;
        }

        var table = GetTable(first.Bit | second.Bit);
        var entity = table < 0 ? default : CreateIn(table);
        if (!entity.IsNone)
        {
            Get(entity, first) = firstValue;
            Get(entity, second) = secondValue;
        }

        return entity;
    }

    public bool DestroyEntity(Entity entity)
    {
        if (!CanChange() || !Contains(entity))
        {
            return false;
        }

        ref var record = ref _records[entity.Slot];
        var table = record.Table;
        var row = record.Row;
        record.Generation++;
        record.Table = 0;
        record.Row = -1;
        record.NextFree = _firstFree;
        _firstFree = entity.Slot;
        _count--;
        RemoveRow(table, row);
        return true;
    }

    public bool Contains(Entity entity)
    {
        if (entity.IsNone || entity.Slot >= _records.Count)
        {
            return false;
        }

        ref readonly var record = ref _records[entity.Slot];
        return record.Row >= 0 && record.Generation == entity.Generation;
    }

    public bool Has<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        return Contains(entity) && (_tables[_records[entity.Slot].Table].Mask & component.Bit) != 0;
    }

    public bool Has(
        Entity entity,
        EntityTag tag)
    {
        return Contains(entity) && (_tables[_records[entity.Slot].Table].Mask & tag.Bit) != 0;
    }

    public bool Add(
        Entity entity,
        EntityTag tag)
    {
        if (!Contains(entity) || !CheckComponent(tag.Bit))
        {
            Checks.Fail("A tag was added to an entity that was destroyed, or isn't one."u8);
            return false;
        }

        if (Has(entity, tag) || !CanChange())
        {
            return false;
        }

        return Move(entity, _tables[_records[entity.Slot].Table].Mask | tag.Bit);
    }

    public bool Remove(
        Entity entity,
        EntityTag tag)
    {
        if (!Has(entity, tag) || !CanChange())
        {
            return false;
        }

        return Move(entity, _tables[_records[entity.Slot].Table].Mask & ~tag.Bit);
    }

    public ref T Get<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        if (!Has(entity, component))
        {
            Checks.Fail("An entity was asked for a component that it doesn't have, or the entity was destroyed."u8);
            return ref Unsafe.NullRef<T>();
        }

        ref readonly var record = ref _records[entity.Slot];
        return ref GetColumn<T>(ref _tables[record.Table], component.Index)[record.Row];
    }

    public void Set<T>(
        Entity entity,
        EntityComponent<T> component,
        in T value)
        where T : unmanaged
    {
        if (!Contains(entity) || !CheckComponent(component.Bit))
        {
            Checks.Fail("A component was set on an entity that was destroyed, or isn't one."u8);
            return;
        }

        if (!Has(entity, component))
        {
            if (!CanChange() || !Move(entity, _tables[_records[entity.Slot].Table].Mask | component.Bit))
            {
                return;
            }
        }

        Get(entity, component) = value;
    }

    public bool Remove<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        if (!Has(entity, component) || !CanChange())
        {
            return false;
        }

        return Move(entity, _tables[_records[entity.Slot].Table].Mask & ~component.Bit);
    }

    public int CountOf(in EntityQuery query)
    {
        var count = 0;
        for (var table = FindTable(query, 0); table >= 0; table = FindTable(query, table + 1))
        {
            count += _tables[table].Count;
        }

        return count;
    }

    public Job Schedule<TJob>(
        WorldState* self,
        in TJob job,
        in EntityQuery query,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IEntityJob
    {
        if (batchSize <= 0 || !Jobs.IsInitialized)
        {
            Checks.Fail("A job on entities was scheduled in batches of {0} items, before the jobs were initialized or with batches of no items."u8, batchSize);
            return default;
        }

        var scheduled = default(Job);
        var isScheduled = false;
        for (var table = FindTable(query, 0); table >= 0; table = FindTable(query, table + 1))
        {
            var batch = new EntityJobBatch<TJob>
            {
                Job = job,
                World = self,
                Table = table
            };
            var count = _tables[table].Count;
            _ = Interlocked.Add(ref _unfinishedBatchCount, (count + batchSize - 1) / batchSize);
            scheduled = Join(scheduled, Jobs.ScheduleBatches(batch, count, batchSize, after));
            isScheduled = true;
        }

        return isScheduled ? scheduled : after;
    }

    internal void FinishBatch()
    {
        _ = Interlocked.Decrement(ref _unfinishedBatchCount);
    }

    internal int FindTable(
        in EntityQuery query,
        int first)
    {
        var tables = _tables.AsSpan();
        for (var table = first; table < tables.Length; table++)
        {
            if (query.Matches(tables[table].Mask) && tables[table].Count > 0)
            {
                return table;
            }
        }

        return -1;
    }

    internal int GetColumnCount(int table)
    {
        return BitOperations.PopCount(_tables[table].Mask & _dataMask);
    }

    internal int GetRowCount(int table)
    {
        return _tables[table].Count;
    }

    internal ReadOnlySpan<Entity> GetEntitiesOfTable(int table)
    {
        ref readonly var found = ref _tables[table];
        return found.EntityBlock.AsSpan<Entity>()[..found.Count];
    }

    internal Span<T> GetColumnOfTable<T>(
        int table,
        EntityComponent<T> component)
        where T : unmanaged
    {
        ref var found = ref _tables[table];
        if ((found.Mask & component.Bit) == 0)
        {
            Checks.Fail("A table of entities was asked for a component that they don't have: add it to the query."u8);
            return default;
        }

        return GetColumn<T>(ref found, component.Index);
    }

    private int Register(int size)
    {
        if (_componentSizes.Count == World.MaximumComponentCount)
        {
            Checks.Fail("A world can have at most {0} components and tags, and one more was registered."u8, World.MaximumComponentCount);
            return -1;
        }

        _ = _componentSizes.Add(size);
        return _componentSizes.Count - 1;
    }

    private static Job Join(
        Job first,
        Job second)
    {
        if (first.IsDone)
        {
            return second;
        }

        return second.IsDone ? first : Jobs.Combine(first, second);
    }

    private bool CheckComponent(ulong bit)
    {
        if (bit == 0 || BitOperations.TrailingZeroCount(bit) >= _componentSizes.Count)
        {
            Checks.Fail("A component was used that wasn't registered."u8);
            return false;
        }

        return true;
    }

    private bool CanChange()
    {
        if (Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("Entities were made, destroyed, or given or lost components while a job ran on their world: wait for the job first."u8);
            return false;
        }

        return true;
    }

    private Entity CreateIn(int table)
    {
        Entity entity;
        if (_firstFree != 0)
        {
            entity = new Entity(_firstFree, _records[_firstFree].Generation);
        }
        else if (_records.Add(default))
        {
            entity = new Entity(_records.Count - 1, 0);
        }
        else
        {
            Checks.Fail("There's no memory left for another entity."u8);
            return default;
        }

        var row = AddRow(table, entity);
        if (row < 0)
        {
            if (_firstFree == 0)
            {
                _records.RemoveAt(_records.Count - 1);
            }

            return default;
        }

        ref var record = ref _records[entity.Slot];
        if (_firstFree == entity.Slot)
        {
            _firstFree = record.NextFree;
        }

        record.Table = table;
        record.Row = row;
        record.NextFree = 0;
        _count++;
        return entity;
    }

    private int GetTable(ulong mask)
    {
        var tables = _tables.AsSpan();
        for (var table = 0; table < tables.Length; table++)
        {
            if (tables[table].Mask == mask)
            {
                return table;
            }
        }

        var columns = _allocator.Allocate<MemoryBlock>(Math.Max(BitOperations.PopCount(mask & _dataMask), 1));
        if (columns.IsEmpty)
        {
            return -1;
        }

        columns.Bytes.Clear();
        var added = new EntityTableState
        {
            Mask = mask,
            Columns = columns
        };
        if (!_tables.Add(added))
        {
            _allocator.Free(columns);
            return -1;
        }

        return _tables.Count - 1;
    }

    private int AddRow(
        int table,
        Entity entity)
    {
        ref var found = ref _tables[table];
        if (found.Count == found.Capacity && !Grow(ref found))
        {
            Checks.Fail("There's no memory left for another entity with these components."u8);
            return -1;
        }

        var row = found.Count;
        found.EntityBlock.AsSpan<Entity>()[row] = entity;
        found.Count++;
        return row;
    }

    private bool Grow(ref EntityTableState table)
    {
        var capacity = Math.Max(FirstRowCapacity, table.Capacity * 2);
        var entityBlock = _allocator.Reallocate(table.EntityBlock, capacity * sizeof(Entity));
        if (entityBlock.IsEmpty)
        {
            return false;
        }

        table.EntityBlock = entityBlock;
        var columns = table.Columns.AsSpan<MemoryBlock>();
        var mask = table.Mask & _dataMask;
        for (var column = 0; mask != 0; column++)
        {
            var component = BitOperations.TrailingZeroCount(mask);
            mask &= mask - 1;
            var grown = _allocator.Reallocate(columns[column], capacity * _componentSizes[component]);
            if (grown.IsEmpty)
            {
                return false;
            }

            columns[column] = grown;
        }

        table.Capacity = capacity;
        return true;
    }

    private void RemoveRow(
        int table,
        int row)
    {
        ref var found = ref _tables[table];
        var last = found.Count - 1;
        if (row != last)
        {
            var entities = found.EntityBlock.AsSpan<Entity>();
            var moved = entities[last];
            entities[row] = moved;
            _records[moved.Slot].Row = row;
            var columns = found.Columns.AsSpan<MemoryBlock>();
            var mask = found.Mask & _dataMask;
            for (var column = 0; mask != 0; column++)
            {
                var size = _componentSizes[BitOperations.TrailingZeroCount(mask)];
                mask &= mask - 1;
                var bytes = columns[column].Bytes;
                bytes.Slice(last * size, size).CopyTo(bytes.Slice(row * size, size));
            }
        }

        found.Count = last;
    }

    private bool Move(
        Entity entity,
        ulong mask)
    {
        var to = GetTable(mask);
        if (to < 0)
        {
            return false;
        }

        var from = _records[entity.Slot].Table;
        var fromRow = _records[entity.Slot].Row;
        var toRow = AddRow(to, entity);
        if (toRow < 0)
        {
            return false;
        }

        ref var source = ref _tables[from];
        ref var target = ref _tables[to];
        var shared = source.Mask & target.Mask & _dataMask;
        while (shared != 0)
        {
            var component = BitOperations.TrailingZeroCount(shared);
            shared &= shared - 1;
            var size = _componentSizes[component];
            var sourceBytes = GetColumnBlock(ref source, component).Bytes;
            var targetBytes = GetColumnBlock(ref target, component).Bytes;
            sourceBytes.Slice(fromRow * size, size).CopyTo(targetBytes.Slice(toRow * size, size));
        }

        RemoveRow(from, fromRow);
        ref var record = ref _records[entity.Slot];
        record.Table = to;
        record.Row = toRow;
        return true;
    }

    private ref MemoryBlock GetColumnBlock(
        ref EntityTableState table,
        int component)
    {
        var column = BitOperations.PopCount(table.Mask & _dataMask & ((1UL << component) - 1));
        return ref table.Columns.GetRef<MemoryBlock>(column);
    }

    private Span<T> GetColumn<T>(
        ref EntityTableState table,
        int component)
        where T : unmanaged
    {
        return GetColumnBlock(ref table, component).AsSpan<T>()[..table.Count];
    }

    private void FreeTable(in EntityTableState table)
    {
        if (!table.Columns.IsEmpty)
        {
            foreach (ref readonly var column in table.Columns.AsSpan<MemoryBlock>())
            {
                _allocator.Free(column);
            }
        }

        _allocator.Free(table.EntityBlock);
        _allocator.Free(table.Columns);
    }
}
