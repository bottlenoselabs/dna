// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct QueueBoundedInline<T, TItems>
    where T : unmanaged
    where TItems : unmanaged
{
    private int _head;
    private int _count;
    private TItems _items;

    public int Count
    {
        readonly get => _count;
        internal set => _count = value;
    }

    public readonly int Capacity => sizeof(TItems) / sizeof(T);

    public readonly bool IsEmpty => _count == 0;

    public readonly bool IsFull => _count == Capacity;

    internal int Head
    {
        readonly get => _head;
        set => _head = value;
    }

    [UnscopedRef]
    internal readonly Span<T> Room
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                ref var queue = ref Unsafe.AsRef(in this);
                return MemoryMarshal.CreateSpan(ref Unsafe.As<TItems, T>(ref queue._items), Capacity);
            }
        }
    }

    [UnscopedRef]
    public readonly ref T this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            if ((uint)index >= (uint)_count)
            {
                _ = ArrayFunctions.CheckIndex(index, _count);
                return ref Room[.._count][index];
            }

            return ref Room[GetSlot(index)];
        }
    }

    [UnscopedRef]
    public readonly ref T Peek()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty QueueBoundedInline was peeked at."u8);
        }

        return ref Room[_head];
    }

    [UnscopedRef]
    public readonly ref T PeekBack()
    {
        if (IsEmpty)
        {
            Checks.Fail("An empty QueueBoundedInline was peeked at."u8);
        }

        return ref Room[GetSlot(Math.Max(_count, 1) - 1)];
    }

    [UnscopedRef]
    public readonly void AsSpans(out Span<T> first, out Span<T> second)
    {
        var firstCount = Math.Min(_count, Capacity - _head);
        first = Room.Slice(_head, firstCount);
        second = Room[..(_count - firstCount)];
    }

    [UnscopedRef]
    public readonly QueueIterator<T> GetEnumerator()
    {
        AsSpans(out var first, out var second);
        return new QueueIterator<T>(first, second);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal readonly int GetSlot(int offset)
    {
        var slot = _head + offset;
        return slot >= Capacity ? slot - Capacity : slot;
    }
}
