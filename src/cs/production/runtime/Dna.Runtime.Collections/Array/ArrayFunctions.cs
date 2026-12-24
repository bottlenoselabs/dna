// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static class ArrayFunctions
{
    public static bool IsCapacityValid<T>(int capacity)
        where T : unmanaged
    {
        return capacity >= 0 && (long)capacity * sizeof(T) <= int.MaxValue - sizeof(ArrayHeader);
    }

    public static int GetSizeBytes<T>(int capacity)
        where T : unmanaged
    {
        return sizeof(ArrayHeader) + (capacity * sizeof(T));
    }

    public static ArrayState* Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite)
        where T : unmanaged
    {
        var header = allocator.Allocate(sizeof(ArrayState), MemoryAllocator.DefaultAlignment, callSite);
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

        ref var state = ref header.GetRef<ArrayState>(0);
        state.Header = header;
        state.Data = data;
        state.Count = 0;
        state.Capacity = capacity;
        return (ArrayState*)header.Address;
    }

    public static bool Grow<T>(
        MemoryAllocator allocator,
        ref ArrayState state,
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

    public static Span<T> GetItems<T>(in ArrayState state)
        where T : unmanaged
    {
        return state.Data.AsSpan<T>()[..state.Count];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ref T GetItem<T>(
        in ArrayState state,
        int index)
        where T : unmanaged
    {
        if ((uint)index >= (uint)state.Count)
        {
            _ = CheckIndex(index, state.Count);
            return ref GetItems<T>(state)[index];
        }

        unsafe
        {
            return ref ((T*)state.Data.Address)[index];
        }
    }

    public static void Add<T>(
        ref ArrayState state,
        in T item)
        where T : unmanaged
    {
        state.Data.GetRef<T>(state.Count++) = item;
    }

    public static void Insert<T>(
        ref ArrayState state,
        int index,
        in T item)
        where T : unmanaged
    {
        var all = state.Data.AsSpan<T>();
        all.Slice(index, state.Count - index).CopyTo(all[(index + 1)..]);
        all[index] = item;
        state.Count++;
    }

    public static void RemoveAt<T>(
        ref ArrayState state,
        int index)
        where T : unmanaged
    {
        var items = GetItems<T>(state);
        items[(index + 1)..].CopyTo(items[index..]);
        state.Count--;
    }

    public static void RemoveAtSwapBack<T>(
        ref ArrayState state,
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

        Checks.Fail("The index {0} is outside an array of {1} items."u8, index, count);
        return false;
    }
}
