// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Deque<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly DequeState* _state;

    internal Deque(MemoryAllocator allocator, DequeState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsFull => Count == Capacity;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref DequeState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A Deque was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public ref T this[int index]
    {
        get
        {
            ref var state = ref State;
            if (!ArrayFunctions.CheckIndex(index, state.Count))
            {
                return ref Unsafe.NullRef<T>();
            }

            return ref state.Data.GetRef<T>(GetSlot(state, index));
        }
    }

    public bool PushBack(in T item)
    {
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A Deque of {0} items is full, so an item wasn't pushed to its back."u8, state.Capacity);
            return false;
        }

        state.Data.GetRef<T>(GetSlot(state, state.Count)) = item;
        state.Count++;
        return true;
    }

    public bool PushFront(in T item)
    {
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A Deque of {0} items is full, so an item wasn't pushed to its front."u8, state.Capacity);
            return false;
        }

        state.Head = GetSlot(state, state.Capacity - 1);
        state.Data.GetRef<T>(state.Head) = item;
        state.Count++;
        return true;
    }

    public T PopFront()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty Deque was popped from its front."u8);
            return default;
        }

        ref var state = ref State;
        var item = state.Data.GetRef<T>(state.Head);
        state.Head = GetSlot(state, 1);
        state.Count--;
        return item;
    }

    public T PopBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty Deque was popped from its back."u8);
            return default;
        }

        ref var state = ref State;
        var item = state.Data.GetRef<T>(GetSlot(state, state.Count - 1));
        state.Count--;
        return item;
    }

    public ref T PeekFront()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty Deque was peeked at."u8);
        }

        ref var state = ref State;
        return ref state.Data.GetRef<T>(state.Head);
    }

    public ref T PeekBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty Deque was peeked at."u8);
        }

        ref var state = ref State;
        return ref state.Data.GetRef<T>(GetSlot(state, Math.Max(state.Count, 1) - 1));
    }

    public void AsSpans(out Span<T> first, out Span<T> second)
    {
        ref var state = ref State;
        var items = state.Data.AsSpan<T>();
        var firstCount = Math.Min(state.Count, state.Capacity - state.Head);
        first = items.Slice(state.Head, firstCount);
        second = items[..(state.Count - firstCount)];
    }

    public void Clear()
    {
        State.Head = 0;
        State.Count = 0;
    }

    public DequeIterator<T> GetEnumerator()
    {
        AsSpans(out var first, out var second);
        return new DequeIterator<T>(first, second);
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
        in DequeState state,
        int offset)
    {
        var slot = state.Head + offset;
        return slot >= state.Capacity ? slot - state.Capacity : slot;
    }
}
