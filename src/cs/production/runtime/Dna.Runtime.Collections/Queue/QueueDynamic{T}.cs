// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct QueueDynamic<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly RingState* _state;

    internal QueueDynamic(MemoryAllocator allocator, RingState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsFull => Count == Capacity;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref RingState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A QueueDynamic was used before it was made, or after making it failed."u8);
            }

            unsafe
            {
                return ref *_state;
            }
        }
    }

    public ref T this[int index] => ref RingFunctions.GetItem<T>(ref State, index);

    [EndsRef]
    public bool Enqueue(in T item)
    {
        var enqueued = item;
        if (!Reserve(State.Count + 1))
        {
            return false;
        }

        RingFunctions.PushBack(ref State, enqueued);
        return true;
    }

    [EndsRef]
    public bool Reserve(int capacity)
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
            Checks.Fail("A QueueDynamic of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, state.Capacity, capacity);
            return false;
        }

        var old = state.Data;
        RingFunctions.MoveTo<T>(ref state, data);
        _allocator.Free(old);
        return true;
    }

    [EndsRef]
    public T Dequeue()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty QueueDynamic was dequeued from."u8);
            return default;
        }

        return RingFunctions.PopFront<T>(ref State);
    }

    public ref T Peek()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty QueueDynamic was peeked at."u8);
        }

        return ref RingFunctions.PeekFront<T>(ref State);
    }

    public ref T PeekBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty QueueDynamic was peeked at."u8);
        }

        return ref RingFunctions.PeekBack<T>(ref State);
    }

    [EndsRef]
    public void Clear()
    {
        State.Head = 0;
        State.Count = 0;
    }

    public RingIterator<T> GetEnumerator()
    {
        RingFunctions.AsSpans<T>(
            State,
            out var first,
            out var second);
        return new RingIterator<T>(first, second);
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
