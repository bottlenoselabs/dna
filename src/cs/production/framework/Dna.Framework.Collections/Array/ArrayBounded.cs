// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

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

        var array = ArrayFunctions.Allocate<T>(allocator, capacity, callSite);
        return array == null ? default : new ArrayBounded<T>(allocator, array, capacity);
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
}
