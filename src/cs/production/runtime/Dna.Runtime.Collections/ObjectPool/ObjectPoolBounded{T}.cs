// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct ObjectPoolBounded<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly ObjectPoolState<T>* _state;
    private readonly uint _generation;

    internal ObjectPoolBounded(MemoryAllocator allocator, ObjectPoolState<T>* state)
    {
        _allocator = allocator;
        _state = state;
        unsafe
        {
            _generation = state->Generation;
        }
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive
    {
        get
        {
            unsafe
            {
                return _allocator.IsAlive && _state->Generation == _generation;
            }
        }
    }

    private ref ObjectPoolState<T> State
    {
        get
        {
            unsafe
            {
                var state = _state;
                if (Checks.IsEnabled && (state == null || state->Generation != _generation))
                {
                    FailUse();
                    return ref Unsafe.NullRef<ObjectPoolState<T>>();
                }

                return ref *state;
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
            Checks.Fail("An ObjectPoolBounded was asked for an item that it doesn't have: it was removed, or it's from another ObjectPoolBounded."u8);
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
            Checks.Fail("An ObjectPoolBounded of {0} items is full, so an item wasn't added."u8, state.Capacity);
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
            ref var state = ref State;
            var header = state.Header;
            state.Generation = 0;
            _allocator.Free(state.Data);
            _allocator.Free(header);
        }
        else if (Checks.IsEnabled && _allocator.IsAlive)
        {
            FailUse();
        }
    }

    private static void FailUse()
    {
        Checks.Fail("An ObjectPoolBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
