// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct IdTableId<T>(uint slot, uint generation) : IEquatable<IdTableId<T>>
    where T : unmanaged
{
    public bool IsNone => Slot == 0;

    public uint Slot { get; } = slot;

    public uint Generation { get; } = generation;

    public static bool operator ==(IdTableId<T> left, IdTableId<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(IdTableId<T> left, IdTableId<T> right)
    {
        return !left.Equals(right);
    }

    public bool Equals(IdTableId<T> other)
    {
        return Slot == other.Slot && Generation == other.Generation;
    }
}
