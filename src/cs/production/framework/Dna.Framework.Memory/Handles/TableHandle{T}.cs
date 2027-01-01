// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct TableHandle<T>(uint slot, uint generation) : IEquatable<TableHandle<T>>
    where T : unmanaged
{
    public bool IsNone => Slot == 0;

    public uint Slot { get; } = slot;

    public uint Generation { get; } = generation;

    public static bool operator ==(TableHandle<T> left, TableHandle<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(TableHandle<T> left, TableHandle<T> right)
    {
        return !left.Equals(right);
    }

    public bool Equals(TableHandle<T> other)
    {
        return Slot == other.Slot && Generation == other.Generation;
    }
}
