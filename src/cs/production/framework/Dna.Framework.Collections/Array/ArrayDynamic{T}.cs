// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct ArrayDynamic<T>
    where T : unmanaged
{
    private readonly MemoryStackArray* _array;
    private readonly uint _generation;

    internal ArrayDynamic(MemoryStackArray* array)
    {
        _array = array;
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

    public bool IsEmpty => Count == 0;

    public bool IsAlive => ArrayFunctions.IsAlive(_array, _generation);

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
            var next = (T*)(array + 1) + count;
            if (next >= array->Limit && !ArrayFunctions.Grow(array, count + 1L))
            {
                return false;
            }

            array->Count = count + 1;
            *next = item;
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
            var next = (T*)(array + 1) + count;
            if (next + items.Length > array->Limit && !ArrayFunctions.Grow(array, (long)count + items.Length))
            {
                return false;
            }

            array->Count = count + items.Length;
            items.CopyTo(new Span<T>(next, items.Length));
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
    public void RemoveAtSwapBack(int index)
    {
        var items = AsSpan();
        if (ArrayFunctions.CheckIndex(index, items.Length))
        {
            items[index] = items[^1];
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
        if (_array != null && (Checks.IsEnabled || IsAlive) && CheckUsable())
        {
            ArrayFunctions.Destroy(_array, _generation);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CheckUsable()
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

    private static void FailUse()
    {
        Checks.Fail("An ArrayDynamic was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
