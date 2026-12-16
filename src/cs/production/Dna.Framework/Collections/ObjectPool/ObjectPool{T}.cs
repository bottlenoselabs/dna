// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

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

    public bool Contains(Handle<T> handle)
    {
        return State.Items.IsAlive(handle);
    }

    public ref T Get(Handle<T> handle)
    {
        ref var items = ref State.Items;
        if (!items.IsAlive(handle))
        {
            Checks.Fail("An ObjectPool was asked for an item that it doesn't have: it was removed, or it's from another ObjectPool."u8);
            return ref Unsafe.NullRef<T>();
        }

        return ref items.GetState(handle.Id);
    }

    public Handle<T> Add(in T item)
    {
        ref var state = ref State;
        var handle = state.Items.Add(item);
        if (handle.IsNone)
        {
            Checks.Fail("An ObjectPool of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return default;
        }

        state.Count++;
        return handle;
    }

    public bool Remove(Handle<T> handle)
    {
        ref var state = ref State;
        if (!state.Items.Remove(handle))
        {
            return false;
        }

        state.Count--;
        return true;
    }

    public void Clear()
    {
        foreach (var entry in this)
        {
            _ = Remove(entry.Handle);
        }
    }

    public ObjectPoolIterator<T> GetEnumerator()
    {
        return new ObjectPoolIterator<T>(ref State.Items);
    }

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
