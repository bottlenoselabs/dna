// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
[AllowCopy]
public readonly struct ArrayFrozen<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly T* _items;
    private readonly int _count;

    internal ArrayFrozen(
        MemoryAllocator allocator,
        in MemoryBlock block,
        int count)
    {
        _allocator = allocator;
        _items = (T*)(block.Address + sizeof(ArrayHeader));
        _count = count;
        Header.Count = count;
    }

    public int Count => _count;

    public bool IsEmpty => _count == 0;

    public bool IsAlive => _items != null && _allocator.IsAlive;

    private ref ArrayHeader Header
    {
        get
        {
            unsafe
            {
                return ref *(ArrayHeader*)((byte*)_items - sizeof(ArrayHeader));
            }
        }
    }

    public ref T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if ((uint)index >= (uint)_count || (Checks.IsEnabled && Header.Count != _count))
            {
                var items = AsSpan();
                _ = ArrayFunctions.CheckIndex(index, _count);
                return ref items[index];
            }

            unsafe
            {
                return ref _items[index];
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
            return new Span<T>(_items, _count);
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
            var block = new MemoryBlock((byte*)_items - sizeof(ArrayHeader), ArrayFunctions.GetSizeBytes<T>(_count), _allocator.Id.Slot, 0);
            _allocator.Free(block);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool CheckUsable()
    {
        if (!Checks.IsEnabled || (_items != null && Header.Count == _count))
        {
            return true;
        }

        Checks.Fail("An ArrayFrozen was used before it was made, after making it failed, or after it was destroyed."u8);
        return false;
    }
}
