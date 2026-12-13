// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly unsafe struct NativeArrayFixed<T> : IEquatable<NativeArrayFixed<T>>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly NativeArrayState* _state;

    internal NativeArrayFixed(MemoryAllocator allocator, NativeArrayState* state)
    {
        _allocator = allocator;
        _state = state;
    }

    public int Count => _state == null ? 0 : State.Count;

    public int Capacity => _state == null ? 0 : State.Capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _state != null && _allocator.IsAlive;

    private ref NativeArrayState State => ref *_state;

    public ref T this[int index]
    {
        get
        {
            var items = AsSpan();
            _ = NativeArrayFunctions.CheckIndex(index, items.Length);
            return ref items[index];
        }
    }

    public static bool operator ==(NativeArrayFixed<T> left, NativeArrayFixed<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(NativeArrayFixed<T> left, NativeArrayFixed<T> right)
    {
        return !left.Equals(right);
    }

    public Span<T> AsSpan()
    {
        return _state == null ? default : NativeArrayFunctions.GetItems<T>(State);
    }

    public bool Add(in T item)
    {
        if (_state == null)
        {
            return false;
        }

        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A NativeArrayFixed of {0} items is full, so an item wasn't added."u8, state.Capacity);
            return false;
        }

        NativeArrayFunctions.Add(ref state, item);
        return true;
    }

    public bool Insert(
        int index,
        in T item)
    {
        if (_state == null || !NativeArrayFunctions.CheckIndex(index, State.Count + 1))
        {
            return false;
        }

        var inserted = item;
        ref var state = ref State;
        if (state.Count == state.Capacity)
        {
            Checks.Fail("A NativeArrayFixed of {0} items is full, so an item wasn't inserted."u8, state.Capacity);
            return false;
        }

        NativeArrayFunctions.Insert(ref state, index, inserted);
        return true;
    }

    public void RemoveAt(int index)
    {
        if (_state != null && NativeArrayFunctions.CheckIndex(index, State.Count))
        {
            NativeArrayFunctions.RemoveAt<T>(ref State, index);
        }
    }

    public void RemoveAtSwapBack(int index)
    {
        if (_state != null && NativeArrayFunctions.CheckIndex(index, State.Count))
        {
            NativeArrayFunctions.RemoveAtSwapBack<T>(ref State, index);
        }
    }

    public void Clear()
    {
        if (_state != null)
        {
            State.Count = 0;
        }
    }

    public NativeIterator<T> GetEnumerator()
    {
        return _state == null ? default : new NativeIterator<T>((T*)State.Data.Address, State.Count);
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

    public bool Equals(NativeArrayFixed<T> other)
    {
        return _state == other._state;
    }

    public override bool Equals(object? obj)
    {
        return obj is NativeArrayFixed<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return ((nint)_state).GetHashCode();
    }
}
