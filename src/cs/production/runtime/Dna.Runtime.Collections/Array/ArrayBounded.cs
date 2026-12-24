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
        if (!ArrayFunctions.IsCapacityValid<T>(capacity))
        {
            Checks.Fail("An ArrayBounded was asked for a capacity of {0} items at {1}."u8, capacity, callSite);
            return default;
        }

        var block = allocator.Allocate(ArrayFunctions.GetSizeBytes<T>(capacity), MemoryAllocator.DefaultAlignment, callSite);
        return block.IsEmpty ? default : new ArrayBounded<T>(allocator, block, capacity);
    }
}
