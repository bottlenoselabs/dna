// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct World
{
    public const int MaximumComponentCount = 256;

    public const int MaximumSystemCount = 64;

    public const int MaximumQueryCount = 256;

    private readonly MemoryAllocator _allocator;
    private readonly WorldState* _state;

    internal World(MemoryAllocator allocator, WorldState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public bool IsAlive => _state != null && _allocator.IsAlive;

    public StringInline Name => _allocator.Name;

    public int Count => State.Count;

    private ref WorldState State
    {
        get
        {
            if (Checks.IsEnabled)
            {
                _ = CheckAlive();
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public static World Create(StringInline name)
    {
        var allocator = Memory.CreateAllocator(Memory.EntitiesBudget, name);
        if (!allocator.IsAlive)
        {
            return default;
        }

        var header = allocator.Allocate<WorldState>(1);
        if (header.IsEmpty)
        {
            allocator.Destroy();
            return default;
        }

        ref var state = ref header.GetRef<WorldState>(0);
        state = default;
        if (!state.Initialize(allocator, header))
        {
            state.Destroy();
            allocator.Free(header);
            allocator.Destroy();
            Checks.Fail("There's no memory left for the world '{0}'."u8, name);
            return default;
        }

        WorldList.Add((WorldState*)header.Address);
        return new World(allocator, (WorldState*)header.Address);
    }

    [EndsRef]
    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        var header = State.Header;
        WorldList.Remove(_state);
        State.Destroy();
        _allocator.Free(header);
        _allocator.Destroy();
    }

    [EndsRef]
    public Entity CreateEntity()
    {
        return State.CreateEntity();
    }

    [EndsRef]
    public Entity CreateEntity(in EntityKind kind)
    {
        return State.CreateEntity(kind);
    }

    public void KeepEntities<T>()
        where T : unmanaged
    {
        State.KeepEntities(EntityComponentIndex<T>.Value);
    }

    public void Set<T>(in T value)
        where T : unmanaged
    {
        State.SetSingleton(value);
    }

    public bool Has<T>()
        where T : unmanaged
    {
        return State.HasSingleton<T>();
    }

    public ref T Get<T>()
        where T : unmanaged
    {
        return ref State.GetSingleton<T>();
    }

    public bool Remove<T>()
        where T : unmanaged
    {
        return State.RemoveSingleton<T>();
    }

    public void AddSystem<T>(
        in T system,
        SystemPhase phase = SystemPhase.OnUpdate)
        where T : unmanaged, ISystem
    {
        State.AddSystem(system, phase);
    }

    public void AddSystem<T>(
        in T system,
        EntityQuery query,
        SystemPhase phase = SystemPhase.OnUpdate)
        where T : unmanaged, IParallelSystem
    {
        State.AddSystem(
            system,
            query,
            phase);
    }

    [EndsRef]
    public void Run<T>(T system)
        where T : unmanaged, ISystem
    {
        State.Run(this, system);
    }

    [EndsRef]
    public void Progress()
    {
        State.Progress(this);
    }

    public void Save([EndsRef] WorldCopy copy)
    {
        State.Save(copy.Bytes);
    }

    [EndsRef]
    public void Restore(WorldCopy copy)
    {
        State.Restore(copy.Bytes.AsSpan());
    }

    public int CountBytes()
    {
        return State.CountBytes();
    }

    public void Write(ArrayBounded<byte> bytes)
    {
        State.Write(bytes);
    }

    [EndsRef]
    public Result Read(ReadOnlySpan<byte> bytes)
    {
        if (!CheckAlive())
        {
            return new Error(ErrorCode.NotSupported, "There's no world to read into."u8);
        }

        var copy = ArrayBounded.Create<byte>(_allocator, bytes.Length);
        if (!copy.IsAlive)
        {
            return new Error(ErrorCode.OutOfMemory, "There's no memory left to read a world."u8);
        }

        _ = copy.AddRange(bytes);
        var read = State.Read(copy.AsSpan());
        copy.Destroy();
        return read.IsError ? read.Error : Result.Success;
    }

    internal bool IsIn(WorldCopy copy)
    {
        return State.IsIn(copy.Bytes.AsSpan());
    }

    internal void WriteText(ArrayDynamic<byte> text)
    {
        State.WriteText(Name, text);
    }

    internal ulong GetStateHash()
    {
        return State.GetStateHash();
    }

    public EntityQuery Query()
    {
        return Find(-1);
    }

    public EntityQuery Query<T>()
        where T : unmanaged
    {
        return Find(EntityComponentIndex<T>.Value);
    }

    public EntityQuery Query<T1, T2>()
        where T1 : unmanaged
        where T2 : unmanaged
    {
        return Query<T1>().With<T2>();
    }

    public EntityQuery Query<T1, T2, T3>()
        where T1 : unmanaged
        where T2 : unmanaged
        where T3 : unmanaged
    {
        return Query<T1>().With<T2>().With<T3>();
    }

    internal Job Schedule<TJob>(
        in TJob job,
        EntityQuery query,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IEntityJob
    {
        return State.Schedule(job, query, batchSize, after);
    }

    public int SystemCount => State.SystemCount;

    public int TableCount => State.TableCount;

    public SystemPhase GetSystemPhase(int system)
    {
        return State.GetSystemPhase(system);
    }

    public StringSpan GetSystemName(int system)
    {
        return State.GetSystemName(system);
    }

    public void InspectSystem(
        int system,
        EntityFields fields)
    {
        State.InspectSystem(system, fields);
    }

    public StringSpan GetComponentName(int component)
    {
        return State.GetComponentName(component);
    }

    public bool HasSingleton(int component)
    {
        return State.HasSingleton(component);
    }

    public void InspectSingleton(
        int component,
        EntityFields fields)
    {
        State.InspectSingleton(component, fields);
    }

    public EntityTable GetTable(int table)
    {
        return new EntityTable(_state, table);
    }

    public bool TryGetRow(
        Entity entity,
        out EntityTable table,
        out int row)
    {
        if (!IsAlive || !State.TryGetRow(entity, out var index, out row))
        {
            table = default;
            row = 0;
            return false;
        }

        table = new EntityTable(_state, index);
        return true;
    }

    private EntityQuery Find(int component)
    {
        return CheckAlive() ? new EntityQuery(_state, State.FindQuery(-1, component, false)) : default;
    }

    private bool CheckAlive()
    {
        if (!IsAlive)
        {
            Checks.Fail("A world was used before it was made, after making it failed, or after it was destroyed."u8);
            return false;
        }

        return true;
    }
}
