// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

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
        ref var items = ref State.Items;
        return id.Pool == _generation && items.IsAlive(id.Item);
    }

    public ref T Get(Id<T> id)
    {
        ref var items = ref State.Items;
        if (id.Pool != _generation || !items.IsAlive(id.Item))
        {
            Checks.Fail("An ObjectPoolBounded was asked for an item that it doesn't have: it was removed, or it's from another ObjectPoolBounded."u8);
            return ref Unsafe.NullRef<T>();
        }

        return ref items.GetState(id.Item.Slot);
    }

    public Id<T> Add(in T item)
    {
        ref var state = ref State;
        var added = state.Items.Add(item);
        if (added.IsNone)
        {
            Checks.Fail("An ObjectPoolBounded of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return default;
        }

        state.Count++;
        return new Id<T>(_generation, added);
    }

    public bool Remove(Id<T> id)
    {
        ref var state = ref State;
        if (id.Pool != _generation || !state.Items.Remove(id.Item))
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
        return new ObjectPoolIterator<T>(ref State.Items, _generation);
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
