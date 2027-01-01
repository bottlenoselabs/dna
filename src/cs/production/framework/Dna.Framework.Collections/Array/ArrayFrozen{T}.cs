// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly struct ArrayFrozen<T>
    where T : unmanaged
{
    private readonly MemoryAllocator _allocator;
    private readonly MemoryStackArray* _array;
    private readonly uint _generation;
    private readonly int _count;

    internal ArrayFrozen(
        MemoryAllocator allocator,
        MemoryStackArray* array,
        int count)
    {
        _allocator = allocator;
        _array = array;
        _count = count;
        unsafe
        {
            _generation = array->Generation;
            array->Count = count;
        }
    }

    public int Count => _count;

    public bool IsEmpty => _count == 0;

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
                if ((uint)index >= (uint)_count || (Checks.IsEnabled && array->Generation != _generation))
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
            return new Span<T>(_array + 1, _count);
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

    private void DestroyOnStack()
    {
        if (CheckUsable() && !MemoryStackFunctions.RemoveArray(_array))
        {
            Checks.Fail("An ArrayFrozen was destroyed before what's above it on its MemoryStack."u8);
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
        Checks.Fail("An ArrayFrozen was used before it was made, after making it failed, or after it was destroyed."u8);
    }
}
