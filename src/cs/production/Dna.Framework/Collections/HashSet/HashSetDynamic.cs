// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class HashSetDynamic
{
    public const int DefaultCapacity = 8;

    public static HashSetDynamic<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged, IHashKey<T>
    {
        return new HashSetDynamic<T>(HashMapDynamic.Create<T, HashSetValue, T>(allocator, capacity, callSite));
    }

    public static HashSetDynamic<T, THashKey> Create<T, THashKey>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
        where THashKey : unmanaged, IHashKey<T>
    {
        return new HashSetDynamic<T, THashKey>(HashMapDynamic.Create<T, HashSetValue, THashKey>(allocator, capacity, callSite));
    }
}
