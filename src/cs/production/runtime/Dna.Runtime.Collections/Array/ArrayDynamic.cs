// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

[PublicAPI]
public static class ArrayDynamic
{
    public static ArrayDynamic<T> Create<T>(MemoryAllocator allocator, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        var stack = MemoryStack.Create(allocator, callSite);
        if (!stack.IsAlive)
        {
            return default;
        }

        var array = stack.AddArray(sizeof(T));
        unsafe
        {
            array->Generation |= MemoryStackArray.OwnsStackBit;
        }

        return new ArrayDynamic<T>(array);
    }

    public static ArrayDynamic<T> Create<T>(MemoryStack stack, MemoryCallSite callSite = default)
        where T : unmanaged
    {
        var array = stack.AddArray(sizeof(T), callSite.Id);
        return array == null ? default : new ArrayDynamic<T>(array);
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
