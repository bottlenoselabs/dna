// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Id<T> : IEquatable<Id<T>>, IHashKey<Id<T>>
    where T : unmanaged
{
    internal Id(uint slot, uint generation)
    {
        Slot = slot;
        Generation = generation;
    }

    public bool IsNone => Slot == 0;

    internal uint Slot { get; }

    internal uint Generation { get; }

    public static bool operator ==(Id<T> left, Id<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Id<T> left, Id<T> right)
    {
        return !left.Equals(right);
    }

    static bool IHashKey<Id<T>>.AreEqual(in Id<T> left, in Id<T> right)
    {
        return left.Equals(right);
    }

    static ulong IHashKey<Id<T>>.GetHash(in Id<T> key)
    {
        return ((ulong)key.Generation << 32) | key.Slot;
    }

    public bool Equals(Id<T> other)
    {
        return Slot == other.Slot && Generation == other.Generation;
    }
}
