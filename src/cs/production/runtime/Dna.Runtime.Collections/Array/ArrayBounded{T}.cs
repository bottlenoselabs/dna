// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct ArrayBounded<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly ArrayHeader* _header;
    private readonly int _capacity;

    internal ArrayBounded(
        MemoryAllocator allocator,
        in MemoryBlock block,
        int capacity)
    {
        _allocator = allocator;
        _header = (ArrayHeader*)block.Address;
        _capacity = capacity;
        unsafe
        {
            _header->Capacity = capacity;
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
                return _header->Count;
            }
        }
    }

    public int Capacity => _capacity;

    public bool IsEmpty => Count == 0;

    public bool IsAlive => _header != null && _allocator.IsAlive;

    public ref T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                if ((uint)index >= (uint)_capacity || index >= _header->Count || (Checks.IsEnabled && _header->Capacity != _capacity))
                {
                    var items = AsSpan();
                    _ = ArrayFunctions.CheckIndex(index, items.Length);
                    return ref items[index];
                }

                return ref ((T*)(_header + 1))[index];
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
            return new Span<T>(_header + 1, _header->Count);
        }
    }

    public bool Add(in T item)
    {
        if (!CheckUsable())
        {
            return false;
        }

        unsafe
        {
            ref var header = ref *_header;
            if (header.Count == header.Capacity)
            {
                Checks.Fail("An ArrayBounded of {0} items is full, so an item wasn't added."u8, _capacity);
                return false;
            }

            ((T*)(_header + 1))[header.Count] = item;
            header.Count++;
        }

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
                _header->Count--;
            }
        }
    }

    public void Clear()
    {
        if (CheckUsable())
        {
            unsafe
            {
                _header->Count = 0;
            }
        }
    }

    public ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(AsSpan());
    }

    public void Destroy()
    {
        if (IsAlive && CheckUsable())
        {
            var block = new MemoryBlock((byte*)_header, ArrayFunctions.GetSizeBytes<T>(_capacity), _allocator.Id.Slot, 0);
            _allocator.Free(block);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CheckUsable()
    {
        unsafe
        {
            if (!Checks.IsEnabled || (_header != null && _header->Capacity == _capacity))
            {
                return true;
            }
        }

        FailUse();
        return false;
    }

    private static void FailUse()
    {
        Checks.Fail("An ArrayBounded was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
