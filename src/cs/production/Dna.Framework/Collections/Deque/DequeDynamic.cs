// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class DequeDynamic
{
    public const int DefaultCapacity = 4;

    public static DequeDynamic<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!DequeFunctions.IsCapacityValid<T>(capacity))
        {
            Checks.Fail("A DequeDynamic was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var state = DequeFunctions.Create<T>(allocator, capacity, callSite);
        return state == null ? default : new DequeDynamic<T>(allocator, state);
    }
}
