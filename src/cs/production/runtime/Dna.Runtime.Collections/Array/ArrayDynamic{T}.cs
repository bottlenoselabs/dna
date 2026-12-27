// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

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

    public Span<T> AddMany(int count)
    {
        if (!CheckUsable() || count == 0)
        {
            return default;
        }

        if (count < 0)
        {
            Checks.Fail("An ArrayDynamic was asked to add {0} items."u8, count);
            return default;
        }

        unsafe
        {
            var before = _array->Count;
            if (!ArrayFunctions.Grow(_array, (long)before + count))
            {
                return default;
            }

            _array->Count = before + count;
            var added = AsSpan()[before..];
            added.Clear();
            return added;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ArrayAdder<T> BeginAdding()
    {
        return CheckUsable() ? new ArrayAdder<T>(_array) : default;
    }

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

    public ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(AsSpan());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

        ArrayFunctions.FailUse(_array, _generation);
        return false;
    }
}
