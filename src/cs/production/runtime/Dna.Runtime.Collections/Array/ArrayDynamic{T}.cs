// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct ArrayDynamic<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly ArrayState* _state;

    internal ArrayDynamic(MemoryAllocator allocator, ArrayState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref ArrayState State
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("An ArrayDynamic was used before it was made, or after making it failed."u8);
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
            return ref ArrayFunctions.GetItem<T>(State, index);
        }
    }

    public Span<T> AsSpan()
    {
        return ArrayFunctions.GetItems<T>(State);
    }

    public bool Add(in T item)
    {
        var added = item;
        ref var state = ref State;
        if (state.Count == state.Capacity && !Reserve(state.Count + 1))
        {
            return false;
        }

        ArrayFunctions.Add(ref state, added);
        return true;
    }

    public bool Insert(
        int index,
        in T item)
    {
        var inserted = item;
        if (!ArrayFunctions.CheckIndex(index, State.Count + 1) || !Reserve(Count + 1))
        {
            return false;
        }

        ArrayFunctions.Insert(ref State, index, inserted);
        return true;
    }

    public bool Reserve(int capacity)
    {
        if (ArrayFunctions.Grow<T>(_allocator, ref State, capacity))
        {
            return true;
        }

        Checks.Fail("An ArrayDynamic of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, State.Capacity, capacity);
        return false;
    }

    public void RemoveAt(int index)
    {
        if (ArrayFunctions.CheckIndex(index, State.Count))
        {
            ArrayFunctions.RemoveAt<T>(ref State, index);
        }
    }

    public void RemoveAtSwapBack(int index)
    {
        if (ArrayFunctions.CheckIndex(index, State.Count))
        {
            ArrayFunctions.RemoveAtSwapBack<T>(ref State, index);
        }
    }

    public void Clear()
    {
        State.Count = 0;
    }

    public ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(ArrayFunctions.GetItems<T>(State));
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
