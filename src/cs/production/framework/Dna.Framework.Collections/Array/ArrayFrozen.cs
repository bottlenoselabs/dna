// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class ArrayFrozen
{
    public static ArrayFrozen<T> Create<T>(
        MemoryAllocator allocator,
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!CheckCount<T>(count, callSite))
        {
            return default;
        }

        var array = ArrayFunctions.Allocate<T>(allocator, count, callSite);
        return array == null ? default : new ArrayFrozen<T>(allocator, array, count);
    }

    internal static bool CheckCount<T>(int count, MemoryCallSite callSite)
        where T : unmanaged
    {
        if (ArrayFunctions.IsCapacityValid<T>(count))
        {
            return true;
        }

        Checks.Fail("An ArrayFrozen was asked for {0} items at {1}."u8, count, callSite);
        return false;
    }
}
