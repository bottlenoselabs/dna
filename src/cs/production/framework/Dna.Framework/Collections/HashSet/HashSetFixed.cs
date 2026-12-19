// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class HashSetFixed
{
    public static HashSetFixed<T, THashKey> Create<T, THashKey>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
        where THashKey : unmanaged, IHashKey<T>
    {
        return new HashSetFixed<T, THashKey>(HashMapFixed.Create<T, HashSetValue, THashKey>(allocator, capacity, callSite));
    }
}
