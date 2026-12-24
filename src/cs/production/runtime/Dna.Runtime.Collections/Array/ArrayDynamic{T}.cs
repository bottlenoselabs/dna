// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public readonly struct ArrayDynamic<T>
    where T : unmanaged
{
    private readonly MemoryRange* _range;
    private readonly uint _generation;

    internal ArrayDynamic(MemoryRange* range)
    {
        _range = range;
        unsafe
        {
            _generation = range->Generation;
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
                return _range->Count;
            }
        }
    }

    public int Capacity
    {
        get
        {
            if (!CheckUsable())
            {
                return 0;
            }

            unsafe
            {
                return _range->Capacity;
            }
        }
    }

    public bool IsEmpty => Count == 0;

    public bool IsAlive
    {
        get
        {
            unsafe
            {
                return _range != null && _range->Generation == _generation;
            }
        }
    }

    public ref T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                var range = _range;
                if ((Checks.IsEnabled && (range == null || range->Generation != _generation)) || (uint)index >= (uint)range->Count)
                {
                    return ref ArrayFunctions.FailItem(this, index);
                }

                return ref ((T*)(range + 1))[index];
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
            return new Span<T>(_range + 1, _range->Count);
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
            var range = _range;
            var count = range->Count;
            if (count == range->Capacity && !ArrayFunctions.GrowRange<T>(range, count + 1))
            {
                return false;
            }

            range->Count = count + 1;
            ((T*)(range + 1))[count] = item;
        }

        return true;
    }

    public bool Insert(
        int index,
        in T item)
    {
        var inserted = item;
        var count = Count;
        if (!ArrayFunctions.CheckIndex(index, count + 1) || !Reserve(count + 1))
        {
            return false;
        }

        unsafe
        {
            _range->Count = count + 1;
        }

        var items = AsSpan();
        items[index..count].CopyTo(items[(index + 1)..]);
        items[index] = inserted;
        return true;
    }

    public bool Reserve(int capacity)
    {
        unsafe
        {
            return CheckUsable() && (capacity <= _range->Capacity || ArrayFunctions.GrowRange<T>(_range, capacity));
        }
    }

    public void RemoveAt(int index)
    {
        var items = AsSpan();
        if (ArrayFunctions.CheckIndex(index, items.Length))
        {
            items[(index + 1)..].CopyTo(items[index..]);
            unsafe
            {
                _range->Count--;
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
                _range->Count--;
            }
        }
    }

    public void Clear()
    {
        if (CheckUsable())
        {
            unsafe
            {
                _range->Count = 0;
            }
        }
    }

    public ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(AsSpan());
    }

    public void Destroy()
    {
        if (IsAlive)
        {
            unsafe
            {
                MemoryRangeFunctions.Give(ref *_range, (long)_range->Count * sizeof(T));
            }
        }
        else if (Checks.IsEnabled && _range != null)
        {
            FailUse();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CheckUsable()
    {
        unsafe
        {
            var range = _range;
            if (!Checks.IsEnabled || (range != null && range->Generation == _generation))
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
