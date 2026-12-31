// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct MemoryAllocatorLinearCpu
{
    private readonly MemoryStack _stack;

    internal MemoryAllocatorLinearCpu(MemoryStack stack)
    {
        _stack = stack;
    }

    public ArrayFrozen<T> CreateArrayFrozen<T>(int count, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return _stack.CreateArrayFrozen<T>(count, callSite);
    }

    public ArrayBounded<T> CreateArrayBounded<T>(int capacity, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        return _stack.CreateArrayBounded<T>(capacity, callSite);
    }

    public StringBounded CreateStringBounded(int capacity, MemoryCallSite callSite = default)
    {
        return _stack.CreateStringBounded(capacity, callSite);
    }

    public StringBuilder CreateStringBuilder(MemoryCallSite callSite = default)
    {
        return _stack.CreateStringBuilder(callSite);
    }

    public HashMapBounded<TKey, TValue> CreateHashMapBounded<TKey, TValue>(int capacity, MemoryCallSite callSite = default)
        where TKey : unmanaged, IHashKey<TKey>
        where TValue : unmanaged
    {
        return _stack.CreateHashMapBounded<TKey, TValue>(capacity, callSite);
    }
}
