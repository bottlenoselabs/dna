// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct ArrayBounded<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly MemoryStackArray* _array;
    private readonly uint _generation;
    private readonly int _capacity;

    internal ArrayBounded(
        MemoryAllocator allocator,
        MemoryStackArray* array,
        int capacity)
    {
        _allocator = allocator;
        _array = array;
        _capacity = capacity;
        unsafe
        {
            _generation = array->Generation;
        }
    }

    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if (!CheckUsable())
            {
                return 0;
            }

            unsafe
            {
                return _array->Count;
            }
        }
    }

    public int Capacity => _capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => (IsOnStack || _allocator.IsAlive) && ArrayFunctions.IsAlive(_array, _generation);

    private bool IsOnStack => _allocator.Handle.IsNone;

    [UnscopedRef]
    public ref T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                var array = _array;
                if ((Checks.IsEnabled && (array == null || array->Generation != _generation)) || (uint)index >= (uint)array->Count)
                {
                    return ref ArrayFunctions.FailItem(this, index);
                }

                return ref ((T*)(array + 1))[index];
            }
        }
    }

    [UnscopedRef]
    public Span<T> AsSpan()
    {
        if (!CheckUsable())
        {
            return default;
        }

        unsafe
        {
            return new Span<T>(_array + 1, _array->Count);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Add(in T item)
    {
        if (!CheckUsable())
        {
            return false;
        }

        unsafe
        {
            var array = _array;
            var count = array->Count;
            if (count == array->Capacity)
            {
                return ArrayFunctions.FailAdd(count);
            }

            ((T*)(array + 1))[count] = item;
            array->Count = count + 1;
        }

        return true;
    }

    public bool AddRange(ReadOnlySpan<T> items)
    {
        if (!CheckUsable())
        {
            return false;
        }

        unsafe
        {
            var array = _array;
            var count = array->Count;
            if (items.Length > array->Capacity - count)
            {
                return ArrayFunctions.FailAddRange(array->Capacity, count, items.Length);
            }

            items.CopyTo(new Span<T>((T*)(array + 1) + count, items.Length));
            array->Count = count + items.Length;
        }

        return true;
    }

    [EndsRef]
    public bool Insert(
        int index,
        in T item)
    {
        var inserted = item;
        var count = Count;
        if (!ArrayFunctions.CheckIndex(index, count + 1) || !Add(inserted))
        {
            return false;
        }

        var items = AsSpan();
        items[index..count].CopyTo(items[(index + 1)..]);
        items[index] = inserted;
        return true;
    }

    [EndsRef]
    public void RemoveAt(int index)
    {
        var items = AsSpan();
        if (ArrayFunctions.CheckIndex(index, items.Length))
        {
            items[(index + 1)..].CopyTo(items[index..]);
            unsafe
            {
                _array->Count--;
            }
        }
    }

    [EndsRef]
    public void Clear()
    {
        if (CheckUsable())
        {
            unsafe
            {
                _array->Count = 0;
            }
        }
    }

    [UnscopedRef]
    public ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(AsSpan());
    }

    [EndsRef]
    public void Destroy()
    {
        if (_array == null || (!Checks.IsEnabled && !IsAlive))
        {
            return;
        }

        if (IsOnStack)
        {
            DestroyOnStack();
        }
        else if (_allocator.IsAlive && CheckUsable())
        {
            ArrayFunctions.Free<T>(_allocator, _array);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool CheckUsable()
    {
        unsafe
        {
            var array = _array;
            if (!Checks.IsEnabled || (array != null && array->Generation == _generation))
            {
                return true;
            }
        }

        FailUse();
        return false;
    }

    internal Span<T> GetMemory()
    {
        unsafe
        {
            return new Span<T>(_array + 1, _capacity);
        }
    }

    internal void SetCount(int count)
    {
        unsafe
        {
            _array->Count = count;
        }
    }

    private void DestroyOnStack()
    {
        if (CheckUsable() && !MemoryStackFunctions.RemoveArray(_array))
        {
            Checks.Fail("An ArrayBounded or a StringBounded was destroyed before what's above it on its MemoryStack."u8);
        }
    }

    private static void FailUse()
    {
        Checks.Fail("An ArrayBounded or a StringBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
