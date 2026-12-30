// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class ArrayDynamic
{
    public static ArrayDynamic<T> Create<T>(MemoryAllocator allocator, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        var stack = allocator.AllocateStack(callSite);
        return stack == null ? default : new ArrayDynamic<T>(MemoryStackFunctions.AddArray(stack, sizeof(T), capacity: 0, callSite: 0));
    }

    public static int IndexOf<T>(this ArrayDynamic<T> items, in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.AsSpan().IndexOf(item);
    }

    public static bool Contains<T>(this ArrayDynamic<T> items, in T item)
        where T : unmanaged, IEquatable<T>
    {
        return items.IndexOf(item) >= 0;
    }
}
