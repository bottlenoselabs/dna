// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct World
{
    public const int MaximumComponentCount = 256;

    private readonly MemoryAllocator _allocator;
    private readonly WorldState* _state;

    private World(MemoryAllocator allocator, WorldState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public bool IsAlive => _state != null && _allocator.IsAlive;

    public StringName Name => _allocator.Name;

    public int Count => State.Count;

    public int ComponentCount => State.ComponentCount;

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

    public static World Create(StringName name)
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

        return new World(allocator, (WorldState*)header.Address);
    }

    public void Destroy()
    {
        if (!IsAlive)
        {
            return;
        }

        var header = State.Header;
        State.Destroy();
        _allocator.Free(header);
        _allocator.Destroy();
    }

    public EntityComponent<T> RegisterComponent<T>()
        where T : unmanaged
    {
        return State.RegisterComponent<T>();
    }

    public EntityTag RegisterTag()
    {
        return State.RegisterTag();
    }

    public Entity CreateEntity()
    {
        return State.CreateEntity();
    }

    public Entity CreateEntity<T>(
        EntityComponent<T> component,
        in T value)
        where T : unmanaged
    {
        return State.CreateEntity(component, value);
    }

    public Entity CreateEntity<T1, T2>(
        EntityComponent<T1> first,
        in T1 firstValue,
        EntityComponent<T2> second,
        in T2 secondValue)
        where T1 : unmanaged
        where T2 : unmanaged
    {
        return State.CreateEntity(first, firstValue, second, secondValue);
    }

    public bool DestroyEntity(Entity entity)
    {
        return State.DestroyEntity(entity);
    }

    public bool Contains(Entity entity)
    {
        return State.Contains(entity);
    }

    public bool Has<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        return State.Has(entity, component);
    }

    public bool Has(
        Entity entity,
        EntityTag tag)
    {
        return State.Has(entity, tag);
    }

    public bool Add(
        Entity entity,
        EntityTag tag)
    {
        return State.Add(entity, tag);
    }

    public bool Remove(
        Entity entity,
        EntityTag tag)
    {
        return State.Remove(entity, tag);
    }

    public ref T Get<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        return ref State.Get(entity, component);
    }

    public void Set<T>(
        Entity entity,
        EntityComponent<T> component,
        in T value)
        where T : unmanaged
    {
        State.Set(entity, component, value);
    }

    public bool Remove<T>(
        Entity entity,
        EntityComponent<T> component)
        where T : unmanaged
    {
        return State.Remove(entity, component);
    }

    public void SetSingleton<T>(
        EntityComponent<T> component,
        in T value)
        where T : unmanaged
    {
        State.SetSingleton(component, value);
    }

    public bool HasSingleton<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return State.HasSingleton(component);
    }

    public ref T GetSingleton<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return ref State.GetSingleton(component);
    }

    public bool RemoveSingleton<T>(EntityComponent<T> component)
        where T : unmanaged
    {
        return State.RemoveSingleton(component);
    }

    public EntityQuery CreateQuery()
    {
        if (!CheckAlive())
        {
            return default;
        }

        var index = State.CreateQuery();
        return index < 0 ? default : new EntityQuery(_state, index);
    }

    public Job Schedule<TJob>(
        in TJob job,
        EntityQuery query,
        int batchSize,
        Job after = default)
        where TJob : unmanaged, IEntityJob
    {
        return State.Schedule(_state, job, query, batchSize, after);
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
