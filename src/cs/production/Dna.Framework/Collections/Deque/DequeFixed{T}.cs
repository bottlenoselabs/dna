// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct DequeFixed<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly DequeState* _state;

    internal DequeFixed(MemoryAllocator allocator, DequeState* state)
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
                Checks.Fail("A DequeFixed was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public ref T this[int index] => ref DequeFunctions.GetItem<T>(ref State, index);

    public bool PushBack(in T item)
    {
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A DequeFixed of {0} items is full, so an item wasn't pushed to its back."u8, state.Capacity);
            return false;
        }

        DequeFunctions.PushBack(ref state, item);
        return true;
    }

    public bool PushFront(in T item)
    {
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A DequeFixed of {0} items is full, so an item wasn't pushed to its front."u8, state.Capacity);
            return false;
        }

        DequeFunctions.PushFront(ref state, item);
        return true;
    }

    public T PopFront()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty DequeFixed was popped from its front."u8);
            return default;
        }

        return DequeFunctions.PopFront<T>(ref State);
    }

    public T PopBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty DequeFixed was popped from its back."u8);
            return default;
        }

        return DequeFunctions.PopBack<T>(ref State);
    }

    public ref T PeekFront()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty DequeFixed was peeked at."u8);
        }

        return ref DequeFunctions.PeekFront<T>(ref State);
    }

    public ref T PeekBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty DequeFixed was peeked at."u8);
        }

        return ref DequeFunctions.PeekBack<T>(ref State);
    }

    public void AsSpans(out Span<T> first, out Span<T> second)
    {
        DequeFunctions.AsSpans(
            State,
            out first,
            out second);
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
}
