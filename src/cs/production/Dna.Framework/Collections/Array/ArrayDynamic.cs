// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static unsafe class ArrayDynamic
{
    public const int DefaultCapacity = 4;

    public static ArrayDynamic<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!ArrayFunctions.IsCapacityValid<T>(capacity))
        {
            Checks.Fail("An ArrayDynamic was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var state = ArrayFunctions.Create<T>(allocator, capacity, callSite);
        return state == null ? default : new ArrayDynamic<T>(allocator, state);
    }
    public static int IndexOf<T>(
        this ArrayDynamic<T> items,
        in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.AsSpan().IndexOf(item);
    }

    public static bool Contains<T>(
        this ArrayDynamic<T> items,
        in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.IndexOf(item) >= 0;
    }
}
