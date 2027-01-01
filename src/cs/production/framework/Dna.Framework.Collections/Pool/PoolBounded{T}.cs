// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct PoolBounded<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly PoolState<T>* _state;
    private readonly uint _generation;

    internal PoolBounded(MemoryAllocator allocator, PoolState<T>* state)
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

    private ref PoolState<T> State
    {
        get
        {
            unsafe
            {
                var state = _state;
                if (Checks.IsEnabled && (state == null || state->Generation != _generation))
                {
                    FailUse();
                    return ref Unsafe.NullRef<PoolState<T>>();
                }

                return ref *state;
            }
        }
    }

    public bool Contains(Handle<T> handle)
    {
        ref var items = ref State.Items;
        return handle.Pool == _generation && items.IsAlive(handle.Item);
    }

    public ref T Get(Handle<T> handle)
    {
        ref var items = ref State.Items;
        if (handle.Pool != _generation || !items.IsAlive(handle.Item))
        {
            Checks.Fail("A PoolBounded was asked for an item that it doesn't have: it was removed, or it's from another PoolBounded."u8);
            return ref Unsafe.NullRef<T>();
        }

        return ref items.GetState(handle.Item.Slot);
    }

    public Handle<T> Add(in T item)
    {
        ref var state = ref State;
        var added = state.Items.Add(item);
        if (added.IsNone)
        {
            Checks.Fail("A PoolBounded of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return default;
        }

        state.Count++;
        return new Handle<T>(_generation, added);
    }

    public bool Remove(Handle<T> handle)
    {
        ref var state = ref State;
        if (handle.Pool != _generation || !state.Items.Remove(handle.Item))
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
            _ = Remove(entry.Handle);
        }
    }

    public PoolIterator<T> GetEnumerator()
    {
        return new PoolIterator<T>(ref State.Items, _generation);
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
        Checks.Fail("A PoolBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
