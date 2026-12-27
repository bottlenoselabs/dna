// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct ObjectPool<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly ObjectPoolState<T>* _state;

    internal ObjectPool(MemoryAllocator allocator, ObjectPoolState<T>* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref ObjectPoolState<T> State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("An ObjectPool was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public bool Contains(Id<T> id)
    {
        return State.Items.IsAlive(id);
    }

    public ref T Get(Id<T> id)
    {
        ref var items = ref State.Items;
        if (!items.IsAlive(id))
        {
            Checks.Fail("An ObjectPool was asked for an item that it doesn't have: it was removed, or it's from another ObjectPool."u8);
            return ref Unsafe.NullRef<T>();
        }

        return ref items.GetState(id.Slot);
    }

    public Id<T> Add(in T item)
    {
        ref var state = ref State;
        var id = state.Items.Add(item);
        if (id.IsNone)
        {
            Checks.Fail("An ObjectPool of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return default;
        }

        state.Count++;
        return id;
    }

    public bool Remove(Id<T> id)
    {
        ref var state = ref State;
        if (!state.Items.Remove(id))
        {
            return false;
        }

        state.Count--;
        return true;
    }

    [EndsRef]
    public void Clear()
    {
        foreach (var entry in this)
        {
            _ = Remove(entry.Id);
        }
    }

    public ObjectPoolIterator<T> GetEnumerator()
    {
        return new ObjectPoolIterator<T>(ref State.Items);
    }

    [EndsRef]
    public void Destroy()
    {
        if (IsAlive)
        {
            var header = State.Header;
            _allocator.Free(State.Data);
            _allocator.Free(header);
        }
    }
}
