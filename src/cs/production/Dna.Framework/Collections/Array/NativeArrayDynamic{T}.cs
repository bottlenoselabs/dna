// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly unsafe struct NativeArrayDynamic<T> : IEquatable<NativeArrayDynamic<T>>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly NativeArrayState* _state;

    internal NativeArrayDynamic(MemoryAllocator allocator, NativeArrayState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => State.Count;

    public int Capacity => State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref NativeArrayState State
    {
        get
        {
            if (Checks.IsEnabled && _state == null)
            {
                Checks.Fail("A NativeArrayDynamic was used before it was made, or after making it failed."u8);
            }

            return ref *_state;
        }
    }

    public ref T this[int index]
    {
        get
        {
            var items = AsSpan();
            _ = NativeArrayFunctions.CheckIndex(index, items.Length);
            return ref items[index];
        }
    }

    public static bool operator ==(NativeArrayDynamic<T> left, NativeArrayDynamic<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(NativeArrayDynamic<T> left, NativeArrayDynamic<T> right)
    {
        return !left.Equals(right);
    }

    public Span<T> AsSpan()
    {
        return NativeArrayFunctions.GetItems<T>(State);
    }

    public bool Add(in T item)
    {
        var added = item;
        if (!Reserve(Count + 1))
        {
            return false;
        }

        NativeArrayFunctions.Add(ref State, added);
        return true;
    }

    public bool Insert(
        int index,
        in T item)
    {
        var inserted = item;
        if (!NativeArrayFunctions.CheckIndex(index, State.Count + 1) || !Reserve(Count + 1))
        {
            return false;
        }

        NativeArrayFunctions.Insert(ref State, index, inserted);
        return true;
    }

    public bool Reserve(int capacity)
    {
        if (NativeArrayFunctions.Grow<T>(_allocator, ref State, capacity))
        {
            return true;
        }

        Checks.Fail("A NativeArrayDynamic of {0} items couldn't grow to {1}, as its allocator had no more memory."u8, State.Capacity, capacity);
        return false;
    }

    public void RemoveAt(int index)
    {
        if (NativeArrayFunctions.CheckIndex(index, State.Count))
        {
            NativeArrayFunctions.RemoveAt<T>(ref State, index);
        }
    }

    public void RemoveAtSwapBack(int index)
    {
        if (NativeArrayFunctions.CheckIndex(index, State.Count))
        {
            NativeArrayFunctions.RemoveAtSwapBack<T>(ref State, index);
        }
    }

    public void Clear()
    {
        State.Count = 0;
    }

    public NativeIterator<T> GetEnumerator()
    {
        return new NativeIterator<T>((T*)State.Data.Address, State.Count);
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

    public bool Equals(NativeArrayDynamic<T> other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is NativeArrayDynamic<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((nint)_state).GetHashCode();
    }
}
