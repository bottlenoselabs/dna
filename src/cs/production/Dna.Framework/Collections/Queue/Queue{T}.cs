// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Queue<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly QueueState* _state;

    internal Queue(MemoryAllocator allocator, QueueState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref QueueState State
    {
        get
        {
            unsafe
            {
                if (Checks.IsEnabled && _state == null)
                {
                    Checks.Fail("A Queue was used before it was made, or after making it failed."u8);
                }

                return ref *_state;
            }
        }
    }

    private T* Items => (T*)State.Data.Address;

    public bool Enqueue(in T item)
    {
        unsafe
        {
            var added = item;
            if (!Reserve(State.Count + 1))
            {
                return false;
            }

            ref var state = ref State;
            Items[GetSlot(state, state.Count)] = added;
            state.Count++;
            return true;
        }
    }

    public T Dequeue()
    {
        unsafe
        {
            if (IsEmpty)
            {
                Checks.Fail("An empty Queue was dequeued from."u8);
                return default;
            }

            ref var state = ref State;
            var item = Items[state.Head];
            state.Head = GetSlot(state, 1);
            state.Count--;
            return item;
        }
    }

    public ref T Peek()
    {
        unsafe
        {
            if (IsEmpty)
            {
                Checks.Fail("An empty Queue was peeked at."u8);
            }

            return ref Items[State.Head];
        }
    }

    public bool Reserve(int capacity)
    {
        unsafe
        {
            ref var state = ref State;
            if (capacity <= state.Capacity)
            {
                return true;
            }

            var grown = (int)Math.Min(Math.Max(capacity, (long)state.Capacity * 2), int.MaxValue / sizeof(T));
            var data = grown < capacity ? default : _allocator.Allocate(grown * sizeof(T), MemoryAllocator.DefaultAlignment);
            if (data.IsEmpty)
            {
                Checks.Fail("A Queue of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, state.Capacity, capacity);
                return false;
            }

            var items = data.AsSpan<T>();
            var all = new Span<T>(state.Data.Address, state.Capacity);
            var first = Math.Min(state.Count, state.Capacity - state.Head);
            all.Slice(state.Head, first).CopyTo(items);
            all[..(state.Count - first)].CopyTo(items[first..]);
            _allocator.Free(state.Data);
            state.Data = data;
            state.Head = 0;
            state.Capacity = grown;
            return true;
        }
    }

    public void Clear()
    {
        State.Head = 0;
        State.Count = 0;
    }

    public QueueIterator<T> GetEnumerator()
    {
        ref var state = ref State;
        return new QueueIterator<T>(Items, state.Capacity, state.Head, state.Count);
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

    private static int GetSlot(
        in QueueState state,
        int offset)
    {
        var slot = state.Head + offset;
        return slot >= state.Capacity ? slot - state.Capacity : slot;
    }
}
