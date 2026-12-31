// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class MemoryAllocatorLinearCpuCollections
{
    public static ArrayFrozen<T> CreateArrayFrozen<T>(
        this MemoryAllocatorLinearCpu memory,
        int count,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return memory.Stack.CreateArrayFrozen<T>(count, callSite);
    }

    public static ArrayBounded<T> CreateArrayBounded<T>(
        this MemoryAllocatorLinearCpu memory,
        int capacity,
        MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return memory.Stack.CreateArrayBounded<T>(capacity, callSite);
    }

    public static StringBounded CreateStringBounded(
        this MemoryAllocatorLinearCpu memory,
        int capacity,
        MemoryCallSite callSite = default)
    {
        return memory.Stack.CreateStringBounded(capacity, callSite);
    }

    public static StringBuilder CreateStringBuilder(this MemoryAllocatorLinearCpu memory, MemoryCallSite callSite = default)
    {
        return memory.Stack.CreateStringBuilder(callSite);
    }

    public static HashMapBounded<TKey, TValue> CreateHashMapBounded<TKey, TValue>(
        this MemoryAllocatorLinearCpu memory,
        int capacity,
        MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        return memory.Stack.CreateHashMapBounded<TKey, TValue>(capacity, callSite);
    }
}
