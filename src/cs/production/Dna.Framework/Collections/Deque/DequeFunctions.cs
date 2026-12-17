// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class DequeFunctions
{
    public static bool IsCapacityValid<T>(int capacity)
        where T : unmanaged
    {
        return capacity >= 1 && (long)capacity * sizeof(T) <= int.MaxValue;
    }

    public static DequeState* Create<T>(
        MemoryAllocator allocator,
        int capacity,
        MemoryCallSite callSite)
        where T : unmanaged
    {
        var header = allocator.Allocate(sizeof(DequeState), MemoryAllocator.DefaultAlignment, callSite);
        if (header.IsEmpty)
        {
            return null;
        }

        var data = allocator.Allocate(capacity * sizeof(T), MemoryAllocator.DefaultAlignment, callSite);
        if (data.IsEmpty)
        {
            allocator.Free(header, callSite);
            return null;
        }

        ref var state = ref header.GetRef<DequeState>(0);
        state.Header = header;
        state.Data = data;
        state.Head = 0;
        state.Count = 0;
        state.Capacity = capacity;
        return (DequeState*)header.Address;
    }

    public static ref T GetItem<T>(ref DequeState state, int index)
        where T : unmanaged
    {
        if (!ArrayFunctions.CheckIndex(index, state.Count))
        {
            return ref Unsafe.NullRef<T>();
        }

        return ref state.Data.GetRef<T>(GetSlot(state, index));
    }

    public static void PushBack<T>(ref DequeState state, T item)
        where T : unmanaged
    {
        state.Data.GetRef<T>(GetSlot(state, state.Count)) = item;
        state.Count++;
    }

    public static void PushFront<T>(ref DequeState state, T item)
        where T : unmanaged
    {
        state.Head = GetSlot(state, state.Capacity - 1);
        state.Data.GetRef<T>(state.Head) = item;
        state.Count++;
    }

    public static T PopFront<T>(ref DequeState state)
        where T : unmanaged
    {
        var item = state.Data.GetRef<T>(state.Head);
        state.Head = GetSlot(state, 1);
        state.Count--;
        return item;
    }

    public static T PopBack<T>(ref DequeState state)
        where T : unmanaged
    {
        var item = state.Data.GetRef<T>(GetSlot(state, state.Count - 1));
        state.Count--;
        return item;
    }

    public static ref T PeekFront<T>(ref DequeState state)
        where T : unmanaged
    {
        return ref state.Data.GetRef<T>(state.Head);
    }

    public static ref T PeekBack<T>(ref DequeState state)
        where T : unmanaged
    {
        return ref state.Data.GetRef<T>(GetSlot(state, Math.Max(state.Count, 1) - 1));
    }

    public static void AsSpans<T>(
        in DequeState state,
        out Span<T> first,
        out Span<T> second)
        where T : unmanaged
    {
        var items = state.Data.AsSpan<T>();
        var firstCount = Math.Min(state.Count, state.Capacity - state.Head);
        first = items.Slice(state.Head, firstCount);
        second = items[..(state.Count - firstCount)];
    }

    public static void MoveTo<T>(ref DequeState state, MemoryBlock data)
        where T : unmanaged
    {
        AsSpans<T>(state, out var first, out var second);
        var items = data.AsSpan<T>();
        first.CopyTo(items);
        second.CopyTo(items[first.Length..]);
        state.Data = data;
        state.Head = 0;
        state.Capacity = items.Length;
    }

    private static int GetSlot(
        in DequeState state,
        int offset)
    {
        var slot = state.Head + offset;
        return slot >= state.Capacity ? slot - state.Capacity : slot;
    }
}
