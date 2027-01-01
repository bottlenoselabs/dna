// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class ArrayFunctions
{
    public static bool IsCapacityValid<T>(int capacity)
        where T : unmanaged
    {
        return capacity >= 0 && (long)capacity * sizeof(T) <= int.MaxValue - MemoryStackArray.SizeBytes;
    }

    public static int GetSizeBytes<T>(int capacity)
        where T : unmanaged
    {
        return MemoryStackArray.SizeBytes + (capacity * sizeof(T));
    }

    public static MemoryStackArray* Allocate<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite)
        where T : unmanaged
    {
        var block = allocator.Allocate(GetSizeBytes<T>(capacity), MemoryAllocator.DefaultAlignment, callSite);
        if (block.IsEmpty)
        {
            return null;
        }

        var array = (MemoryStackArray*)block.Address;
        unsafe
        {
            array->Generation = MemoryStackFunctions.GetNextBlockGeneration();
            array->Capacity = capacity;
        }

        return array;
    }

    public static void Free<T>(MemoryAllocator allocator, MemoryStackArray* array)
        where T : unmanaged
    {
        unsafe
        {
            array->Generation = 0;
            allocator.Free(new MemoryBlock((byte*)array, GetSizeBytes<T>(array->Capacity), allocator.Handle.Slot));
        }
    }

    public static bool Grow(MemoryStackArray* array, long itemCount)
    {
        if (MemoryStackFunctions.GrowArray(array, itemCount))
        {
            return true;
        }

        Checks.Fail("An ArrayDynamic couldn't grow to {0} items: it holds at most {1} items and at most {2} bytes, as MemoryOptions.MaximumStackBytes says, and the computer needs to have memory left."u8, itemCount, int.MaxValue, MemoryStackFunctions.MaximumBytes);
        return false;
    }

    public static void Destroy(MemoryStackArray* array, uint generation)
    {
        unsafe
        {
            if (MemoryStackFunctions.EndGeneration(ref array->Generation, generation))
            {
                MemoryStackFunctions.Destroy(array->Stack);
            }
        }
    }

    public static bool IsAlive(MemoryStackArray* array, uint generation)
    {
        unsafe
        {
            return array != null && array->Generation == generation;
        }
    }

    public static ref T FailItem<T>(ArrayDynamic<T> items, int index)
        where T : unmanaged
    {
        unsafe
        {
            return ref *FailItem(items.AsSpan(), index);
        }
    }

    public static ref T FailItem<T>(ArrayBounded<T> items, int index)
        where T : unmanaged
    {
        unsafe
        {
            return ref *FailItem(items.AsSpan(), index);
        }
    }

    public static ref T FailItem<T>(ArrayFrozen<T> items, int index)
        where T : unmanaged
    {
        unsafe
        {
            return ref *FailItem(items.AsSpan(), index);
        }
    }

    public static bool FailAdd(int capacity)
    {
        Checks.Fail("An ArrayBounded of {0} items is full, so an item wasn't added."u8, capacity);
        return false;
    }

    public static bool FailAddRange(
        int capacity,
        int count,
        int addedCount)
    {
        Checks.Fail("An ArrayBounded of {0} items has {1}, so there's no room for {2} more, and none was added."u8, capacity, count, addedCount);
        return false;
    }

    public static bool CheckIndex(
        int index,
        int count)
    {
        if ((uint)index < (uint)count)
        {
            return true;
        }

        Checks.Fail("The index {0} is outside an array of {1} items."u8, index, count);
        return false;
    }

    private static T* FailItem<T>(ReadOnlySpan<T> items, int index)
        where T : unmanaged
    {
        _ = CheckIndex(index, items.Length);
        unsafe
        {
            return (T*)Unsafe.AsPointer(ref Unsafe.AsRef(in items[index]));
        }
    }
}
