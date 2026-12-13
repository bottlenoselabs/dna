// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static unsafe class NativeArrayFunctions
{
    public static bool IsCapacityValid<T>(int capacity)
        where T : unmanaged
    {
        return capacity >= 0 && (long)capacity * sizeof(T) <= int.MaxValue;
    }

    public static NativeArrayState* Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite)
        where T : unmanaged
    {
        var header = allocator.Allocate(sizeof(NativeArrayState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return null;
        }

        var data = allocator.Allocate(Math.Max(capacity * sizeof(T), 1), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return null;
        }

        var state = (NativeArrayState*)header.Address;
        state->Header = header;
        state->Data = data;
        state->Count = 0;
        state->Capacity = capacity;
        return state;
    }

    public static bool Grow<T>(
        MemoryAllocator allocator,
        ref NativeArrayState state,
        int capacity)
        where T : unmanaged
    {
        if (capacity <= state.Capacity)
        {
            return true;
        }

        var grown = (int)Math.Min(Math.Max(Math.Max(capacity, (long)state.Capacity * 2), 4), int.MaxValue / sizeof(T));
        if (grown < capacity)
        {
            return false;
        }

        var data = allocator.Allocate(grown * sizeof(T), MemoryAllocator.DefaultAlignment);
        if (data.IsEmpty)
        {
            return false;
        }

        GetItems<T>(state).CopyTo(data.AsSpan<T>());
        allocator.Free(state.Data);
        state.Data = data;
        state.Capacity = grown;
        return true;
    }

    public static Span<T> GetItems<T>(in NativeArrayState state)
        where T : unmanaged
    {
        return new Span<T>(state.Data.Address, state.Count);
    }

    public static void Add<T>(
        ref NativeArrayState state,
        in T item)
        where T : unmanaged
    {
        ((T*)state.Data.Address)[state.Count++] = item;
    }

    public static void Insert<T>(
        ref NativeArrayState state,
        int index,
        in T item)
        where T : unmanaged
    {
        var all = new Span<T>(state.Data.Address, state.Capacity);
        all.Slice(index, state.Count - index).CopyTo(all[(index + 1)..]);
        all[index] = item;
        state.Count++;
    }

    public static void RemoveAt<T>(
        ref NativeArrayState state,
        int index)
        where T : unmanaged
    {
        var items = GetItems<T>(state);
        items[(index + 1)..].CopyTo(items[index..]);
        state.Count--;
    }

    public static void RemoveAtSwapBack<T>(
        ref NativeArrayState state,
        int index)
        where T : unmanaged
    {
        var items = GetItems<T>(state);
        items[index] = items[^1];
        state.Count--;
    }

    public static bool CheckIndex(
        int index,
        int count)
    {
        if ((uint)index < (uint)count)
        {
            return true;
        }

        Checks.Fail("The index {0} is outside a native array of {1} items."u8, index, count);
        return false;
    }
}
