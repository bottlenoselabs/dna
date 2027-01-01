// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct WorldState
{
    private const int FirstRowCapacity = 16;
    private const int MaximumRememberedMoveCount = 256;

    public MemoryBlock Header;
    public WorldState* Previous;
    public WorldState* Next;

    private MemoryAllocator _allocator;
    private ArrayDynamic<EntityRecord> _records;
    private ArrayDynamic<EntityTableState> _tables;
    private HashMapBounded<EntityTableMove, int> _moves;
    private ArrayBounded<EntityQueryState> _queries;
    private ArrayDynamic<int> _queryTables;
    private EntityRegistryState* _registry;
    private ArrayBounded<SystemState> _systems;
    private EntityCommandList _commands;
    private MemoryBlock _jobCommands;
    private int _usedJobCommandCount;
    private MemoryStack _stack;
    private bool _isDeferring;
    private bool _isProgressing;
    private int _firstFree;
    private int _count;
    private int _unfinishedBatchCount;
    private long _progressCount;
    private WorldSingletons _singletons;
    private EntityMask _keptComponents;

    public readonly int Count => _count;

    public readonly MemoryAllocator Allocator => _allocator;

    private readonly bool IsDeferring => _isDeferring || EntityJobCommands.Current.World == Self;

    private readonly WorldState* Self => (WorldState*)Header.Address;

    public bool Initialize(
        MemoryAllocator allocator,
        in MemoryBlock header)
    {
        Header = header;
        _allocator = allocator;
        _records = ArrayDynamic.Create<EntityRecord>(_allocator);
        _tables = ArrayDynamic.Create<EntityTableState>(_allocator);
        _moves = HashMapBounded.Create<EntityTableMove, int>(_allocator, MaximumRememberedMoveCount);
        _queries = ArrayBounded.Create<EntityQueryState>(_allocator, World.MaximumQueryCount);
        _queryTables = ArrayDynamic.Create<int>(_allocator);
        unsafe
        {
            _registry = EntityRegistry.Current;
        }

        _systems = ArrayBounded.Create<SystemState>(_allocator, World.MaximumSystemCount);
        _commands = default;
        _jobCommands = default;
        _usedJobCommandCount = 0;
        _stack = MemoryStack.Create(_allocator);
        _isDeferring = false;
        _isProgressing = false;
        _firstFree = 0;
        _count = 0;
        _unfinishedBatchCount = 0;
        _progressCount = 0;
        _singletons = default;
        _keptComponents = default;
        var empty = default(EntityMask);
        return _records.IsAlive && _tables.IsAlive && _moves.IsAlive && _queries.IsAlive && _queryTables.IsAlive && _systems.IsAlive && _stack.IsAlive && _records.Add(default) && GetTable(empty) == 0;
    }

    public void Destroy()
    {
        if (Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("A world was destroyed while a job ran on its entities: wait for the job first."u8);
        }

        if (_systems.IsAlive)
        {
            foreach (ref readonly var system in _systems.AsSpan())
            {
                unsafe
                {
                    system.Code.Destroy((nint)system.Data.Address);
                }

                _allocator.Free(system.Data);
            }
        }

        _systems.Destroy();
        _systems = default;
        _commands.Free(_allocator);
        FreeJobCommands();
        _stack.Destroy();
        _stack = default;
        _isDeferring = false;
        _isProgressing = false;
        if (_tables.IsAlive)
        {
            foreach (ref var table in _tables.AsSpan())
            {
                FreeTable(ref table);
            }
        }

        foreach (ref readonly var singleton in _singletons[..])
        {
            _allocator.Free(singleton);
        }

        _queryTables.Destroy();
        _queries.Destroy();
        _moves.Destroy();
        _tables.Destroy();
        _records.Destroy();
        _singletons = default;
        _queryTables = default;
        _queries = default;
        _tables = default;
        _moves = default;
        _records = default;
        _allocator = default;
        Header = default;
        _firstFree = 0;
        _count = 0;
        _unfinishedBatchCount = 0;
    }

    public Entity CreateEntity()
    {
        if (!CanChange())
        {
            return default;
        }

        Entity entity;
        if (_firstFree != 0)
        {
            entity = new Entity(Self, _firstFree, _records[_firstFree].Generation);
        }
        else if (_records.Add(default))
        {
            entity = new Entity(Self, _records.Count - 1, 0);
        }
        else
        {
            Checks.Fail("There's no memory left for another entity."u8);
            return default;
        }

        var row = AddRow(0, entity);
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

        record.Table = 0;
        record.Row = row;
        record.NextFree = 0;
        record.SourceCount = 0;
        record.IsDying = false;
        _count++;
        return entity;
    }

    public Entity CreateEntity(in EntityKind kind)
    {
        var mask = kind.Mask;
        var entity = CreateEntity();
        if (entity.IsNone || mask.IsEmpty)
        {
            return entity;
        }

        if (IsDeferring)
        {
            unsafe
            {
                Defer(EntityCommandKind.MoveToKind, entity, -1, MemoryMarshal.AsBytes(new ReadOnlySpan<EntityMask>(in mask)));
            }

            return entity;
        }

        _ = MoveToKind(entity, mask);
        return entity;
    }

    public void DestroyEntity(Entity entity)
    {
        if (!Contains(entity))
        {
            return;
        }

        if (IsDeferring)
        {
            Defer(EntityCommandKind.Destroy, entity, -1, default);
            return;
        }

        if (!CanChange() || _records[entity.Slot].IsDying)
        {
            return;
        }

        if (IsTableKept(_records[entity.Slot].Table))
        {
            Checks.Fail("An entity was destroyed that the game needs: it has a component that World.KeepEntities was called with."u8);
            return;
        }

        _records[entity.Slot].IsDying = true;
        if (_records[entity.Slot].SourceCount > 0)
        {
            ReleaseSources(entity);
        }

        ReleaseTargets(entity);
        ref var record = ref _records[entity.Slot];
        var table = record.Table;
        var row = record.Row;
        record.IsDying = false;
        record.SourceCount = 0;
        record.Generation++;
        record.Table = 0;
        record.Row = -1;
        record.NextFree = _firstFree;
        _firstFree = entity.Slot;
        _count--;
        RemoveRow(table, row);
    }

    public void KeepEntities(int component)
    {
        _keptComponents.Add(component);
    }

    public readonly bool IsTableKept(int table)
    {
        return _tables[table].Mask.HasAny(_keptComponents);
    }

    public readonly bool TryGetRow(
        Entity entity,
        out int table,
        out int row)
    {
        if (!Contains(entity))
        {
            table = 0;
            row = 0;
            return false;
        }

        ref readonly var record = ref _records[entity.Slot];
        table = record.Table;
        row = record.Row;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public readonly bool Contains(Entity entity)
    {
        if (!entity.IsOf(Self) || entity.Slot <= 0 || entity.Slot >= _records.Count)
        {
            return false;
        }

        ref readonly var record = ref _records[entity.Slot];
        return record.Row >= 0 && record.Generation == entity.Generation;
    }

    public void Set<T>(
        Entity entity,
        in T value)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.CheckData(index, sizeof(T)) || !CheckAlive(entity))
        {
            return;
        }

        ref readonly var record = ref _records[entity.Slot];
        ref var table = ref _tables[record.Table];
        if (table.Mask.Has(index))
        {
            GetColumnBlock(ref table, index).GetRef<T>(record.Row) = value;
            if (CanChangeBeWaiting(entity))
            {
                Defer(EntityCommandKind.Keep, entity, index, default);
            }

            return;
        }

        if (IsDeferring)
        {
            unsafe
            {
                Defer(EntityCommandKind.Set, entity, index, MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
            }

            return;
        }

        var addedValue = value;
        if (CanChange() && MoveWith(entity, index))
        {
            Get<T>(entity) = addedValue;
        }
    }

    public void Add<T>(Entity entity)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.CheckTag(index) || !CheckAlive(entity))
        {
            return;
        }

        if (HasIndex(entity, index))
        {
            if (CanChangeBeWaiting(entity))
            {
                Defer(EntityCommandKind.Keep, entity, index, default);
            }

            return;
        }

        if (IsDeferring)
        {
            Defer(EntityCommandKind.Add, entity, index, default);
            return;
        }

        if (CanChange())
        {
            _ = MoveWith(entity, index);
        }
    }

    public void Remove<T>(Entity entity)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (index < 0 || !Contains(entity))
        {
            return;
        }

        var has = _tables[_records[entity.Slot].Table].Mask.Has(index);
        if (!has && !CanChangeBeWaiting(entity))
        {
            return;
        }

        if (IsDeferring)
        {
            Defer(EntityCommandKind.Remove, entity, index, default);
            return;
        }

        if (CanChange())
        {
            _ = MoveWithout(entity, index);
        }
    }

    public readonly bool Has<T>(Entity entity)
        where T : unmanaged
    {
        return HasIndex(entity, EntityComponentIndex<T>.Value);
    }

    public ref T Get<T>(Entity entity)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (index >= 0 && Contains(entity))
        {
            ref readonly var record = ref _records[entity.Slot];
            ref var table = ref _tables[record.Table];
            if (table.Mask.Has(index) && EntityComponents.IsData(index, sizeof(T)))
            {
                return ref GetColumnBlock(ref table, index).GetRef<T>(record.Row);
            }
        }

        Checks.Fail("An entity was asked for a component that it doesn't have, or the entity was destroyed."u8);
        return ref Unsafe.NullRef<T>();
    }

    public void AddRelationship<T>(
        Entity entity,
        Entity target)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.CheckRelationship(index) || !CheckAlive(entity))
        {
            return;
        }

        if (!Contains(target) || target == entity)
        {
            Checks.Fail("A relationship's target was destroyed, is of another world, or is the entity itself."u8);
            return;
        }

        if (IsDeferring)
        {
            unsafe
            {
                Defer(EntityCommandKind.Set, entity, index, MemoryMarshal.AsBytes(new ReadOnlySpan<Entity>(in target)));
            }

            return;
        }

        if (!CanChange() || (!HasIndex(entity, index) && !MoveWith(entity, index)))
        {
            return;
        }

        SetTarget(entity, index, target);
    }

    public readonly Entity GetTarget<T>(Entity entity)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.IsRelationship(index) || !HasIndex(entity, index))
        {
            return default;
        }

        ref readonly var record = ref _records[entity.Slot];
        ref readonly var table = ref _tables[record.Table];
        return ReadColumnBlock(in table, index).AsSpan<Entity>()[record.Row];
    }

    public void SetSingleton<T>(in T value)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        if (!EntityComponents.CheckData(index, sizeof(T)) || !CanChange())
        {
            return;
        }

        ref var block = ref _singletons[index];
        if (block.IsEmpty)
        {
            block = _allocator.Allocate(Math.Max(sizeof(T), 1));
            if (block.IsEmpty)
            {
                return;
            }
        }

        block.GetRef<T>(0) = value;
    }

    public readonly bool HasSingleton<T>()
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        return index >= 0 && !_singletons[index].IsEmpty;
    }

    public ref T GetSingleton<T>()
        where T : unmanaged
    {
        if (!HasSingleton<T>())
        {
            Checks.Fail("A world was asked for a singleton that it doesn't have: set it first."u8);
            return ref Unsafe.NullRef<T>();
        }

        return ref _singletons[EntityComponentIndex<T>.Value].GetRef<T>(0);
    }

    public bool RemoveSingleton<T>()
        where T : unmanaged
    {
        if (!HasSingleton<T>() || !CanChange())
        {
            return false;
        }

        ref var block = ref _singletons[EntityComponentIndex<T>.Value];
        _allocator.Free(block);
        block = default;
        return true;
    }

    public void AddSystem<T>(
        in T system,
        SystemPhase phase)
        where T : unmanaged, ISystem
    {
        if (_isProgressing)
        {
            Checks.Fail("A system was added to a world while its systems ran."u8);
            return;
        }

        var data = _allocator.Allocate(Math.Max(sizeof(T), 1));
        if (data.IsEmpty)
        {
            return;
        }

        data.GetRef<T>(0) = system;
        var added = new SystemState
        {
            Data = data,
            Phase = phase
        };
        SystemFunctions<T>.CreateCode(out added.Code);
        unsafe
        {
            EntityRegistry.Current->UseSystem(ref added);
        }

        InsertSystem(added);
    }

    public void AddSystem<T>(
        in T system,
        EntityQuery query,
        SystemPhase phase)
        where T : unmanaged, IParallelSystem
    {
        if (_isProgressing)
        {
            Checks.Fail("A system was added to a world while its systems ran."u8);
            return;
        }

        if (!query.IsOf(Self))
        {
            Checks.Fail("A parallel system was added with a query of another world, or one that no world made."u8);
            return;
        }

        var data = _allocator.Allocate(sizeof(ParallelSystemData<T>));
        if (data.IsEmpty)
        {
            return;
        }

        data.GetRef<ParallelSystemData<T>>(0) = new ParallelSystemData<T>
        {
            System = system,
            Query = query
        };
        var added = new SystemState
        {
            Data = data,
            Phase = phase
        };
        ParallelSystemFunctions<T>.CreateCode(out added.Code);
        unsafe
        {
            EntityRegistry.Current->UseSystem(ref added);
        }

        InsertSystem(added);
    }

    public void ReplaceSystems()
    {
        foreach (ref var system in _systems.AsSpan())
        {
            unsafe
            {
                _registry->UseSystem(ref system);
            }
        }
    }

    private void InsertSystem(in SystemState added)
    {
        if (added.Code.ProgressesPerRun < 1)
        {
            Checks.Fail("A system was added that runs once in fewer than one progress."u8);
            _allocator.Free(added.Data);
            return;
        }

        if (_systems.Count == World.MaximumSystemCount)
        {
            Checks.Fail("There can be at most {0} systems in a world, and one more was added."u8, World.MaximumSystemCount);
            _allocator.Free(added.Data);
            return;
        }

        var systems = _systems.AsSpan();
        var position = systems.Length;
        while (position > 0 && systems[position - 1].Phase > added.Phase)
        {
            position--;
        }

        _ = _systems.Insert(position, added);
    }

    public void Run<T>(World world, T system)
        where T : unmanaged, ISystem
    {
        var isInASystem = IsDeferring;
        if (!isInASystem)
        {
            _isDeferring = true;
        }

        unsafe
        {
            SystemFunctions<T>.Run((nint)(&system), world);
        }

        if (!isInASystem)
        {
            EndSystem();
        }
    }

    public void Progress(World world)
    {
        if (_isProgressing || IsDeferring)
        {
            Checks.Fail("A world's systems were run while they ran."u8);
            return;
        }

        _isProgressing = true;
        _progressCount++;
        var isTimed = Profiler.IsRecording;
        if (isTimed)
        {
            var name = world.Name;
            Profiler.Begin(name);
        }

        var timedPhase = -1;
        for (var index = 0; index < _systems.Count; index++)
        {
            ref readonly var system = ref _systems[index];
            if (_progressCount % system.Code.ProgressesPerRun != 0)
            {
                continue;
            }

            if (isTimed)
            {
                timedPhase = BeginTimingSystem(system, timedPhase);
            }

            var data = (nint)system.Data.Address;
            _isDeferring = true;
            unsafe
            {
                var run = system.Code.Run;
                run(data, world);
            }

            EndSystem();
            if (isTimed)
            {
                Profiler.End();
            }
        }

        if (isTimed)
        {
            if (timedPhase >= 0)
            {
                Profiler.End();
            }

            Profiler.End();
        }

        _isProgressing = false;
    }

    private void EndSystem()
    {
        _isDeferring = false;
        if (Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("A system ended while a job that it scheduled ran on its world's entities: wait for the job in the system."u8);
            return;
        }

        ApplyDeferred();
    }

    private static int BeginTimingSystem(
        in SystemState system,
        int timedPhase)
    {
        var phase = (int)system.Phase;
        if (phase != timedPhase)
        {
            if (timedPhase >= 0)
            {
                Profiler.End();
            }

            Profiler.Begin(SystemPhaseFunctions.GetName(system.Phase));
        }

        Profiler.Begin(system.Code.Describer.GetName(), system.Code.BudgetShare);
        return phase;
    }

    public int FindQuery(
        int query,
        int component,
        bool isExcluded)
    {
        if (component < 0 && query >= 0)
        {
            return query;
        }

        var included = query < 0 ? default : _queries[query].Included;
        var excluded = query < 0 ? default : _queries[query].Excluded;
        if (component >= 0 && isExcluded)
        {
            excluded.Add(component);
        }
        else if (component >= 0)
        {
            included.Add(component);
        }

        var queries = _queries.AsSpan();
        for (var found = 0; found < queries.Length; found++)
        {
            if (queries[found].Included.IsSameAs(included) && queries[found].Excluded.IsSameAs(excluded))
            {
                return found;
            }
        }

        return CreateQuery(included, excluded);
    }

    public readonly int CountOfQuery(int query)
    {
        ref readonly var found = ref _queries[query];
        var count = 0;
        var tables = _queryTables.AsSpan().Slice(found.FirstQueryTable, found.TableCount);
        foreach (var table in tables)
        {
            count += _tables[table].Count;
        }

        return count;
    }

    public readonly int FindTableOfQuery(
        int query,
        ref int position)
    {
        ref readonly var found = ref _queries[query];
        for (position++; position < found.TableCount; position++)
        {
            var table = _queryTables[found.FirstQueryTable + position];
            if (_tables[table].Count > 0)
            {
                return table;
            }
        }

        return -1;
    }

    public readonly uint GetChangeCountOfTable(int table)
    {
        return _tables[table].ChangeCount;
    }

    public Job Schedule<TJob>(
        in TJob job,
        EntityQuery query,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IEntityJob
    {
        if (batchSize <= 0 || !Jobs.IsInitialized)
        {
            Checks.Fail("A job on entities was scheduled in batches of {0} items, before the jobs were initialized or with batches of no items."u8, batchSize);
            return default;
        }

        if (!query.IsOf(Self))
        {
            Checks.Fail("A job on entities was scheduled with a query of another world, or one that no world made."u8);
            return default;
        }

        var commands = _isDeferring ? CreateJobCommands(query, batchSize) : null;
        var scheduled = default(Job);
        var isScheduled = false;
        foreach (var table in query)
        {
            var count = table.Count;
            var batchCount = (count + batchSize - 1) / batchSize;
            var batch = new EntityJobBatch<TJob>
            {
                Job = job,
                World = Self,
                Table = table.Index,
                Commands = commands,
                BatchSize = batchSize
            };
            if (commands != null)
            {
                commands += batchCount;
            }

            _ = Interlocked.Add(ref _unfinishedBatchCount, batchCount);
            var tableJob = Jobs.ScheduleBatches(
                batch,
                JobTypeName<TJob>.Value,
                count,
                batchSize,
                after);
            scheduled = Join(scheduled, tableJob);
            isScheduled = true;
        }

        return isScheduled ? scheduled : after;
    }

    internal void FinishBatch()
    {
        _ = Interlocked.Decrement(ref _unfinishedBatchCount);
    }

    internal readonly ulong GetStateHash()
    {
        var hash = BytesHash.Add(BytesHash.Empty, (ulong)_progressCount);
        hash = BytesHash.Add(hash, HashTables());
        hash = BytesHash.Add(hash, HashSingletons());
        return BytesHash.Add(hash, HashSystems());
    }

    private readonly ulong HashTables()
    {
        var hash = 0UL;
        foreach (ref readonly var table in _tables.AsSpan())
        {
            if (table.Count > 0)
            {
                hash += HashTable(table);
            }
        }

        return hash;
    }

    private readonly ulong HashTable(in EntityTableState table)
    {
        var hash = 0UL;
        var component = table.Mask.FindShared(table.Mask, 0);
        while (component >= 0)
        {
            hash += HashColumn(table, component);
            component = component + 1 < World.MaximumComponentCount ? table.Mask.FindShared(table.Mask, component + 1) : -1;
        }

        return EntityStateFunctions.Hash(hash, table.Entities.Block.AsSpan<Entity>()[..table.Count]);
    }

    private readonly ulong HashColumn(in EntityTableState table, int component)
    {
        ref readonly var describer = ref ReadDescriber(component);
        if (EntityComponents.IsTag(component))
        {
            return describer.Hash(0, 0);
        }

        ref readonly var block = ref ReadColumnBlock(table, component);
        if (!EntityComponents.IsRelationship(component))
        {
            return describer.Hash((nint)block.Address, table.Count);
        }

        var hash = describer.Hash(0, 0);
        return describer.IsState ? EntityStateFunctions.Hash(hash, block.AsSpan<Entity>()[..table.Count]) : hash;
    }

    private readonly ulong HashSingletons()
    {
        var hash = 0UL;
        for (var component = 0; component < World.MaximumComponentCount; component++)
        {
            if (HasSingleton(component))
            {
                hash += ReadDescriber(component).Hash((nint)_singletons[component].Address, 1);
            }
        }

        return hash;
    }

    private readonly ulong HashSystems()
    {
        var hash = 0UL;
        foreach (ref readonly var system in _systems.AsSpan())
        {
            hash += system.Code.Describer.Hash((nint)system.Data.Address, 1);
        }

        return hash;
    }

    internal readonly int SystemCount => _systems.Count;

    internal readonly int TableCount => _tables.Count;

    internal readonly SystemPhase GetSystemPhase(int system)
    {
        return _systems[system].Phase;
    }

    internal readonly StringSpan GetSystemName(int system)
    {
        return _systems[system].Code.Describer.GetName();
    }

    internal readonly void InspectSystem(
        int system,
        EntityFields fields)
    {
        ref readonly var found = ref _systems[system];
        found.Code.Describer.Inspect((nint)found.Data.Address, fields);
    }

    internal readonly StringSpan GetComponentName(int component)
    {
        return component >= 0 && component < World.MaximumComponentCount ? ReadDescriber(component).GetName() : default;
    }

    internal readonly bool HasSingleton(int component)
    {
        return component >= 0 && component < World.MaximumComponentCount && !_singletons[component].IsEmpty;
    }

    internal readonly void InspectSingleton(
        int component,
        EntityFields fields)
    {
        if (HasSingleton(component))
        {
            ReadDescriber(component).Inspect((nint)_singletons[component].Address, fields);
        }
    }

    internal readonly bool HasComponentOfTable(
        int table,
        int component)
    {
        return component >= 0 && component < World.MaximumComponentCount && _tables[table].Mask.Has(component);
    }

    internal readonly void InspectComponentOfTable(
        int table,
        int component,
        int row,
        EntityFields fields)
    {
        ref readonly var found = ref _tables[table];
        if (!HasComponentOfTable(table, component) || !EntityComponents.DataMask.Has(component) || EntityComponents.IsRelationship(component) || row < 0 || row >= found.Count)
        {
            return;
        }

        var address = (nint)ReadColumnBlock(in found, component).Address;
        ReadDescriber(component).Inspect(address + ((nint)row * EntityComponents.GetSize(component)), fields);
    }

    internal readonly Entity GetTargetOfTable(
        int table,
        int component,
        int row)
    {
        ref readonly var found = ref _tables[table];
        if (!HasComponentOfTable(table, component) || !EntityComponents.IsRelationship(component) || row < 0 || row >= found.Count)
        {
            return default;
        }

        return ReadColumnBlock(in found, component).AsSpan<Entity>()[row];
    }

    internal readonly int GetColumnCount(int table)
    {
        return _tables[table].Mask.CountShared(EntityComponents.DataMask);
    }

    internal readonly int GetRowCount(int table)
    {
        return _tables[table].Count;
    }

    internal readonly ReadOnlySpan<Entity> GetEntitiesOfTable(int table)
    {
        ref readonly var found = ref _tables[table];
        return found.Entities.Block.AsSpan<Entity>()[..found.Count];
    }

    internal readonly ReadOnlySpan<Entity> GetTargetsOfTable<T>(int table)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        ref readonly var found = ref _tables[table];
        if (!EntityComponents.IsRelationship(index) || !found.Mask.Has(index))
        {
            Checks.Fail("A table of entities was asked for the targets of a relationship that they don't have: add it to the query."u8);
            return default;
        }

        return ReadColumnBlock(in found, index).AsSpan<Entity>()[..found.Count];
    }

    internal Span<T> GetColumnOfTable<T>(int table)
        where T : unmanaged
    {
        var index = EntityComponentIndex<T>.Value;
        ref var found = ref _tables[table];
        if (index < 0 || !found.Mask.Has(index) || EntityComponents.GetSize(index) == 0 || EntityComponents.IsRelationship(index))
        {
            Checks.Fail("A table of entities was asked for a component that they don't have: add it to the query."u8);
            return default;
        }

        return GetColumn<T>(ref found, index);
    }

    private readonly ref readonly EntityTypeFunctions ReadDescriber(int component)
    {
        unsafe
        {
            return ref _registry->Components[component].Functions;
        }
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

    private static ref readonly MemoryBlock ReadColumnBlock(
        in EntityTableState table,
        int component)
    {
        var column = table.Mask.CountSharedBelow(EntityComponents.DataMask, component);
        return ref table.Columns.GetRef<EntityTableColumn>(column).Memory.Block;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ref MemoryBlock GetColumnBlock(
        ref EntityTableState table,
        int component)
    {
        var column = table.Mask.CountSharedBelow(EntityComponents.DataMask, component);
        return ref table.Columns.GetRef<EntityTableColumn>(column).Memory.Block;
    }

    private static Span<T> GetColumn<T>(
        scoped ref EntityTableState table,
        int component)
        where T : unmanaged
    {
        return GetColumnBlock(ref table, component).AsSpan<T>()[..table.Count];
    }

    private readonly bool CheckAlive(Entity entity)
    {
        if (!Contains(entity))
        {
            Checks.Fail("An entity that was destroyed, or is of another world, was given a component or tag."u8);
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly bool HasIndex(
        Entity entity,
        int index)
    {
        return index >= 0 && Contains(entity) && _tables[_records[entity.Slot].Table].Mask.Has(index);
    }

    private void Defer(
        EntityCommandKind kind,
        Entity entity,
        int component,
        ReadOnlySpan<byte> value)
    {
        var command = new EntityCommand
        {
            Entity = entity,
            Kind = kind,
            Component = component,
            Size = value.Length
        };
        var commands = FindCommands();
        if (commands == null)
        {
            Checks.Fail("Entities were changed from a job that no system scheduled: only the jobs of a system can change entities, and its changes are made after it ends."u8);
            return;
        }

        ref var record = ref _records[entity.Slot];
        if (kind != EntityCommandKind.Keep && !record.IsChangeWaiting)
        {
            record.IsChangeWaiting = true;
        }

        unsafe
        {
            _ = commands->Write(_allocator, command, value);
        }
    }

    private readonly EntityCommandList* FindCommands()
    {
        var current = EntityJobCommands.Current;
        unsafe
        {
            return current.World == Self ? current.List : &Self->_commands;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly bool CanChangeBeWaiting(Entity entity)
    {
        return _records[entity.Slot].IsChangeWaiting || _usedJobCommandCount != 0;
    }

    private EntityCommandList* CreateJobCommands(
        EntityQuery query,
        int batchSize)
    {
        var batchCount = 0;
        foreach (var table in query)
        {
            batchCount += (table.Count + batchSize - 1) / batchSize;
        }

        if (batchCount == 0)
        {
            return null;
        }

        if (_usedJobCommandCount != 0)
        {
            Checks.Fail("A system scheduled a second job on entities: it can schedule one each time it runs."u8);
            return null;
        }

        var neededLength = batchCount * sizeof(EntityCommandList);
        if (_jobCommands.Length < neededLength)
        {
            var grown = _allocator.Reallocate(_jobCommands, neededLength);
            if (grown.IsEmpty)
            {
                return null;
            }

            _jobCommands = grown;
        }

        _usedJobCommandCount = batchCount;
        return (EntityCommandList*)_jobCommands.Address;
    }

    private void ApplyDeferred()
    {
        var jobCommands = _jobCommands.AsSpan<EntityCommandList>()[.._usedJobCommandCount];
        var keeps = FindKeeps(jobCommands);
        Apply(ref _commands, keeps, 0);
        var list = 0;
        foreach (ref var commands in jobCommands)
        {
            list++;
            Apply(ref commands, keeps, list);
        }

        keeps.Destroy();
        _usedJobCommandCount = 0;
    }

    private void Apply(
        ref EntityCommandList commands,
        HashMapBounded<EntityCommandTarget, EntityCommandPlace> keeps,
        int list)
    {
        var offset = commands.HasOnlyKeeps ? commands.Length : 0;
        while (offset < commands.Length)
        {
            offset = commands.Read(offset, out var command, out var value);
            _records[command.Entity.Slot].IsChangeWaiting = false;
            if (!Contains(command.Entity) || !CanChange())
            {
                continue;
            }

            var has = command.Component >= 0 && HasIndex(command.Entity, command.Component);
            switch (command.Kind)
            {
                case EntityCommandKind.Set:
                    SetBytes(command.Entity, command.Component, value);
                    break;
                case EntityCommandKind.Add when !has:
                    _ = MoveWith(command.Entity, command.Component);
                    break;
                case EntityCommandKind.Remove when has && !IsKeptLater(keeps, command, new EntityCommandPlace(list, offset)):
                    _ = MoveWithout(command.Entity, command.Component);
                    break;
                case EntityCommandKind.Destroy:
                    DestroyEntity(command.Entity);
                    break;
                case EntityCommandKind.MoveToKind:
                    EntityMask kind;
                    unsafe
                    {
                        kind = MemoryMarshal.Read<EntityMask>(value);
                    }

                    _ = MoveToKind(command.Entity, kind);
                    break;
                default:
                    break;
            }
        }

        commands.Clear();
    }

    private readonly HashMapBounded<EntityCommandTarget, EntityCommandPlace> FindKeeps(ReadOnlySpan<EntityCommandList> jobCommands)
    {
        var keepCount = _commands.KeepCount;
        var removeCount = _commands.RemoveCount;
        foreach (ref readonly var commands in jobCommands)
        {
            keepCount += commands.KeepCount;
            removeCount += commands.RemoveCount;
        }

        if (keepCount == 0 || removeCount == 0)
        {
            return default;
        }

        var keeps = _stack.CreateHashMapBounded<EntityCommandTarget, EntityCommandPlace>(keepCount);
        AddKeeps(_commands, keeps, 0);
        for (var index = 0; index < jobCommands.Length; index++)
        {
            AddKeeps(jobCommands[index], keeps, index + 1);
        }

        return keeps;
    }

    private static void AddKeeps(
        in EntityCommandList commands,
        HashMapBounded<EntityCommandTarget, EntityCommandPlace> keeps,
        int list)
    {
        if (commands.KeepCount == 0)
        {
            return;
        }

        var offset = 0;
        while (offset < commands.Length)
        {
            offset = commands.Read(offset, out var command, out _);
            if (command.Kind == EntityCommandKind.Keep)
            {
                _ = keeps.Set(new EntityCommandTarget(command), new EntityCommandPlace(list, offset));
            }
        }
    }

    private static bool IsKeptLater(
        HashMapBounded<EntityCommandTarget, EntityCommandPlace> keeps,
        in EntityCommand command,
        EntityCommandPlace place)
    {
        return keeps.IsAlive && keeps.TryGetValue(new EntityCommandTarget(command), out var kept) && kept.IsAfter(place);
    }

    private void FreeJobCommands()
    {
        foreach (ref var commands in _jobCommands.AsSpan<EntityCommandList>())
        {
            commands.Free(_allocator);
        }

        _allocator.Free(_jobCommands);
        _jobCommands = default;
        _usedJobCommandCount = 0;
    }

    private void SetBytes(
        Entity entity,
        int component,
        ReadOnlySpan<byte> value)
    {
        if (EntityComponents.IsRelationship(component))
        {
            Entity target;
            unsafe
            {
                target = MemoryMarshal.Read<Entity>(value);
            }

            SetTargetOrRelease(entity, component, target);
            return;
        }

        if (!HasIndex(entity, component) && !MoveWith(entity, component))
        {
            return;
        }

        ref readonly var record = ref _records[entity.Slot];
        var column = GetColumnBlock(ref _tables[record.Table], component).Bytes;
        value.CopyTo(column.Slice(record.Row * value.Length, value.Length));
    }

    private int CreateQuery(
        in EntityMask included,
        in EntityMask excluded)
    {
        if (Volatile.Read(ref _unfinishedBatchCount) != 0)
        {
            Checks.Fail("A query was made while a job ran on its world's entities: make it before the job, and keep it."u8);
            return -1;
        }

        if (_queries.Count == World.MaximumQueryCount)
        {
            Checks.Fail("There can be at most {0} different queries in a world, and one more was made."u8, World.MaximumQueryCount);
            return -1;
        }

        var query = new EntityQueryState
        {
            Included = included,
            Excluded = excluded
        };
        AddTablesOfQuery(ref query);
        _ = _queries.Add(query);
        return _queries.Count - 1;
    }

    private readonly void AddTablesOfQuery(ref EntityQueryState query)
    {
        query.FirstQueryTable = _queryTables.Count;
        query.TableCount = 0;
        var tables = _tables.AsSpan();
        for (var table = 0; table < tables.Length; table++)
        {
            if (query.Matches(tables[table].Mask) && _queryTables.Add(table))
            {
                query.TableCount++;
            }
        }
    }

    private int GetTable(in EntityMask mask)
    {
        var tables = _tables.AsSpan();
        for (var table = 0; table < tables.Length; table++)
        {
            if (tables[table].Mask.IsSameAs(mask))
            {
                return table;
            }
        }

        if (!CreateColumns(mask, out var columns))
        {
            return -1;
        }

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

        var index = _tables.Count - 1;
        var insertedCount = 0;
        foreach (ref var query in _queries.AsSpan())
        {
            query.FirstQueryTable += insertedCount;
            if (query.Matches(mask) && _queryTables.Insert(query.FirstQueryTable + query.TableCount, index))
            {
                query.TableCount++;
                insertedCount++;
            }
        }

        return index;
    }

    private readonly bool CreateColumns(
        in EntityMask mask,
        out MemoryBlock columns)
    {
        ref readonly var dataMask = ref EntityComponents.DataMask;
        var count = mask.CountShared(dataMask);
        if (count == 0)
        {
            columns = default;
            return true;
        }

        columns = _allocator.Allocate<EntityTableColumn>(count);
        var component = -1;
        foreach (ref var column in columns.AsSpan<EntityTableColumn>())
        {
            component = mask.FindShared(dataMask, component + 1);
            column.Component = component;
            column.Size = EntityComponents.GetSize(component);
        }

        return !columns.IsEmpty;
    }

    private int AddRow(
        int table,
        Entity entity)
    {
        ref var found = ref _tables[table];
        if (found.Count == found.Capacity && !Grow(ref found))
        {
            Checks.Fail("There's no room for another entity with these components: the computer has no memory left, or one component of them all would take more than 2 GB or MemoryOptions.MaximumStackBytes."u8);
            return -1;
        }

        var row = found.Count;
        found.Entities.Block.AsSpan<Entity>()[row] = entity;
        found.Count++;
        found.ChangeCount++;
        return row;
    }

    [EndsRef]
    private bool Grow(ref EntityTableState table)
    {
        var capacity = Math.Max(FirstRowCapacity, table.Capacity * 2);
        if (!table.Entities.Grow(_allocator, capacity * (long)sizeof(Entity)))
        {
            return false;
        }

        foreach (ref var column in table.Columns.AsSpan<EntityTableColumn>())
        {
            if (!column.Memory.Grow(_allocator, capacity * (long)column.Size))
            {
                return false;
            }
        }

        table.Capacity = capacity;
        return true;
    }

    [EndsRef]
    private void RemoveRow(
        int table,
        int row)
    {
        ref var found = ref _tables[table];
        var last = found.Count - 1;
        if (row != last)
        {
            var entities = found.Entities.Block.AsSpan<Entity>();
            var moved = entities[last];
            entities[row] = moved;
            _records[moved.Slot].Row = row;
            foreach (ref readonly var column in found.Columns.AsSpan<EntityTableColumn>())
            {
                column.GetRow(last).CopyTo(column.GetRow(row));
            }
        }

        found.Count = last;
        found.ChangeCount++;
    }

    private bool MoveWith(
        Entity entity,
        int component)
    {
        var to = FindTableOfMove(_records[entity.Slot].Table, component, true);
        return to >= 0 && Move(entity, to);
    }

    private bool MoveWithout(
        Entity entity,
        int component)
    {
        if (EntityComponents.IsRelationship(component))
        {
            ReleaseTarget(entity, component);
        }

        var to = FindTableOfMove(_records[entity.Slot].Table, component, false);
        return to >= 0 && Move(entity, to);
    }

    private bool MoveToKind(
        Entity entity,
        in EntityMask kind)
    {
        var from = _records[entity.Slot].Table;
        var mask = _tables[from].Mask;
        mask.AddAll(kind);
        if (mask.IsSameAs(_tables[from].Mask))
        {
            return true;
        }

        var to = GetTable(mask);
        return to >= 0 && Move(entity, to);
    }

    private int FindTableOfMove(
        int from,
        int component,
        bool isAdding)
    {
        var move = new EntityTableMove
        {
            Table = from,
            Component = component,
            IsAdding = isAdding
        };
        if (_moves.TryGetValue(move, out var found))
        {
            return found;
        }

        var mask = _tables[from].Mask;
        if (isAdding)
        {
            mask.Add(component);
        }
        else
        {
            mask.Remove(component);
        }

        var to = GetTable(mask);
        if (to < 0)
        {
            return -1;
        }

        if (_moves.IsFull)
        {
            _moves.Clear();
        }

        _ = _moves.Set(move, to);
        return to;
    }

    private bool Move(
        Entity entity,
        int to)
    {
        var from = _records[entity.Slot].Table;
        var fromRow = _records[entity.Slot].Row;
        var toRow = AddRow(to, entity);
        if (toRow < 0)
        {
            return false;
        }

        var fromColumns = _tables[from].Columns.AsSpan<EntityTableColumn>();
        var next = 0;
        foreach (ref readonly var toColumn in _tables[to].Columns.AsSpan<EntityTableColumn>())
        {
            while (next < fromColumns.Length && fromColumns[next].Component < toColumn.Component)
            {
                next++;
            }

            if (next < fromColumns.Length && fromColumns[next].Component == toColumn.Component)
            {
                fromColumns[next].GetRow(fromRow).CopyTo(toColumn.GetRow(toRow));
            }
            else
            {
                toColumn.GetRow(toRow).Clear();
            }
        }

        RemoveRow(from, fromRow);
        ref var record = ref _records[entity.Slot];
        record.Table = to;
        record.Row = toRow;
        return true;
    }

    private void SetTargetOrRelease(
        Entity entity,
        int component,
        Entity target)
    {
        var has = HasIndex(entity, component);
        if (Contains(target))
        {
            if (has || MoveWith(entity, component))
            {
                SetTarget(entity, component, target);
            }
        }
        else if (component == EntityComponents.GetIndex<ChildOf>())
        {
            DestroyEntity(entity);
        }
        else if (has)
        {
            _ = MoveWithout(entity, component);
        }
    }

    private void SetTarget(
        Entity entity,
        int component,
        Entity target)
    {
        ref readonly var record = ref _records[entity.Slot];
        ref var slot = ref GetColumnBlock(ref _tables[record.Table], component).AsSpan<Entity>()[record.Row];
        if (Contains(slot))
        {
            _records[slot.Slot].SourceCount--;
        }

        slot = target;
        _records[target.Slot].SourceCount++;
    }

    private void ReleaseTarget(
        Entity entity,
        int component)
    {
        ref readonly var record = ref _records[entity.Slot];
        ref var slot = ref GetColumnBlock(ref _tables[record.Table], component).AsSpan<Entity>()[record.Row];
        if (Contains(slot))
        {
            _records[slot.Slot].SourceCount--;
        }

        slot = default;
    }

    private void ReleaseTargets(Entity entity)
    {
        var mask = _tables[_records[entity.Slot].Table].Mask;
        ref readonly var relationshipMask = ref EntityComponents.RelationshipMask;
        for (var component = mask.FindShared(relationshipMask, 0); component >= 0; component = mask.FindShared(relationshipMask, component + 1))
        {
            ReleaseTarget(entity, component);
        }
    }

    private void ReleaseSources(Entity target)
    {
        var sources = _stack.CreateArrayBounded<EntityCommand>(_records[target.Slot].SourceCount);
        ref readonly var relationshipMask = ref EntityComponents.RelationshipMask;
        for (var table = 0; table < _tables.Count; table++)
        {
            ref var found = ref _tables[table];
            for (var component = found.Mask.FindShared(relationshipMask, 0); component >= 0; component = found.Mask.FindShared(relationshipMask, component + 1))
            {
                ReadOnlySpan<Entity> targets = GetColumnBlock(ref found, component).AsSpan<Entity>()[..found.Count];
                ReadOnlySpan<Entity> entities = found.Entities.Block.AsSpan<Entity>()[..found.Count];
                for (var row = 0; row < targets.Length; row++)
                {
                    if (targets[row] == target && !_records[entities[row].Slot].IsDying)
                    {
                        var source = new EntityCommand
                        {
                            Entity = entities[row],
                            Component = component
                        };
                        _ = sources.Add(source);
                    }
                }
            }
        }

        var childOf = EntityComponents.GetIndex<ChildOf>();
        foreach (ref readonly var source in sources)
        {
            if (!HasIndex(source.Entity, source.Component))
            {
                continue;
            }

            if (source.Component == childOf)
            {
                DestroyEntity(source.Entity);
            }
            else
            {
                _ = MoveWithout(source.Entity, source.Component);
            }
        }

        sources.Destroy();
    }

    private readonly void FreeTable(ref EntityTableState table)
    {
        foreach (ref var column in table.Columns.AsSpan<EntityTableColumn>())
        {
            column.Memory.Free(_allocator);
        }

        table.Entities.Free(_allocator);
        _allocator.Free(table.Columns);
    }
}
