// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ArrayFixed<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly ArrayState* _state;

    internal ArrayFixed(MemoryAllocator allocator, ArrayState* state)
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
        get
        {
            unsafe
            {
                if (Checks.IsEnabled && _state == null)
                {
                    Checks.Fail("An ArrayFixed was used before it was made, or after making it failed."u8);
                }

                return ref *_state;
            }
        }
    }

    public ref T this[int index]
    {
        get
        {
            var items = AsSpan();
            _ = ArrayFunctions.CheckIndex(index, items.Length);
            return ref items[index];
        }
    }

    public Span<T> AsSpan()
    {
        return ArrayFunctions.GetItems<T>(State);
    }

    public bool Add(in T item)
    {
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("An ArrayFixed of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return false;
        }

        ArrayFunctions.Add(ref state, item);
        return true;
    }

    public bool Insert(
        int index,
        in T item)
    {
        if (!ArrayFunctions.CheckIndex(index, State.Count + 1))
        {
            return false;
        }

        var inserted = item;
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("An ArrayFixed of {0} items is full, so an item wasn't inserted."u8, state.Capacity);
            return false;
        }

        ArrayFunctions.Insert(ref state, index, inserted);
        return true;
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
        return new ArrayIterator<T>((T*)State.Data.Address, State.Count);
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
