// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class ArrayBounded
{
    public static ArrayBounded<T> Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!CheckCapacity<T>(capacity, callSite))
        {
            return default;
        }

        var block = allocator.Allocate(GetSizeBytes<T>(capacity), MemoryAllocator.DefaultAlignment, callSite);
        if (block.IsEmpty)
        {
            return default;
        }

        var array = (MemoryStackArray*)block.Address;
        unsafe
        {
            array->Generation = MemoryStackFunctions.GetNextBlockGeneration();
            array->Capacity = capacity;
        }

        return new ArrayBounded<T>(allocator, array, capacity);
    }

    internal static bool CheckCapacity<T>(int capacity, MemoryCallSite callSite)
        where T : unmanaged
    {
        if (ArrayFunctions.IsCapacityValid<T>(capacity))
        {
            return true;
        }

        Checks.Fail("An ArrayBounded was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
        return false;
    }

    internal static int GetSizeBytes<T>(int capacity)
        where T : unmanaged
    {
        return MemoryStackArray.SizeBytes + (capacity * sizeof(T));
    }
}
