// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class NativeHashSet
{
    public const int DefaultCapacity = 8;

    public static NativeHashSet<T> Create<T>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged, IHashKey<T>
    {
        return new NativeHashSet<T>(NativeHashMap.Create<T, NativeHashSetValue, T>(allocator, capacity, callSite));
    }

    public static NativeHashSet<T, THashKey> Create<T, THashKey>(
        MemoryAllocator allocator,
        int capacity = DefaultCapacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
        where THashKey : unmanaged, IHashKey<T>
    {
        return new NativeHashSet<T, THashKey>(NativeHashMap.Create<T, NativeHashSetValue, THashKey>(allocator, capacity, callSite));
    }
}
