// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class MemoryStackCollections
{
    public static ArrayBounded<T> CreateArrayBounded<T>(
        this MemoryStack stack,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        if (!ArrayBounded.CheckCapacity<T>(capacity, callSite))
        {
            return default;
        }

        var array = stack.AddArray(sizeof(T), capacity, callSite);
        return array == null ? default : new ArrayBounded<T>(default, array, capacity);
    }
}
