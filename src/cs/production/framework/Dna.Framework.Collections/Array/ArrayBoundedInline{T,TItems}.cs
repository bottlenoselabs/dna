// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public struct ArrayBoundedInline<T, TItems>
    where T : unmanaged
    where TItems : unmanaged
{
    private int _count;
    private TItems _items;

    public int Count
    {
        readonly get => _count;
        internal set => _count = value;
    }

    public readonly int Capacity => sizeof(TItems) / sizeof(T);

    public readonly bool IsEmpty => _count == 0;

    [UnscopedRef]
    internal readonly Span<T> Room
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            unsafe
            {
                ref var array = ref Unsafe.AsRef(in this);
                return MemoryMarshal.CreateSpan(ref Unsafe.As<TItems, T>(ref array._items), Capacity);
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
                return ref AsSpan()[index];
            }

            return ref Room[index];
        }
    }

    [UnscopedRef]
    public readonly Span<T> AsSpan()
    {
        return Room[.._count];
    }

    [UnscopedRef]
    public readonly ArrayIterator<T> GetEnumerator()
    {
        return new ArrayIterator<T>(AsSpan());
    }
}
