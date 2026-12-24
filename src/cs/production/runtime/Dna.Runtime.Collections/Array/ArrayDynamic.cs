// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class ArrayDynamic
{
    public const int DefaultCapacity = 4;

    public static ArrayDynamic<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (capacity < 0 || ArrayFunctions.GetRangeSizeBytes<T>(capacity) > MemoryRangeFunctions.ReservedBytes)
        {
            Checks.Fail("An ArrayDynamic was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var range = allocator.AllocateRange(ArrayFunctions.GetRangeSizeBytes<T>(capacity), callSite);
        if (range == null)
        {
            return default;
        }

        ArrayFunctions.SetRangeCapacity<T>(range);
        return new ArrayDynamic<T>(range);
    }

    public static int IndexOf<T>(this ArrayDynamic<T> items, in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.AsSpan().IndexOf(item);
    }

    public static bool Contains<T>(this ArrayDynamic<T> items, in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.IndexOf(item) >= 0;
    }
}
