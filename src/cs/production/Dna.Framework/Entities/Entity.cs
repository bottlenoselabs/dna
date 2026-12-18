// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Entity : IEquatable<Entity>, IHashKey<Entity>
{
    internal Entity(int slot, uint generation)
    {
        Slot = slot;
        Generation = generation;
    }

    public bool IsNone => Slot == 0;

    internal int Slot { get; }

    internal uint Generation { get; }

    public static bool operator ==(Entity left, Entity right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Entity left, Entity right)
    {
        return !left.Equals(right);
    }

    static bool IHashKey<Entity>.AreEqual(in Entity left, in Entity right)
    {
        return left.Equals(right);
    }

    static ulong IHashKey<Entity>.GetHash(in Entity key)
    {
        return ((ulong)key.Generation << 32) | (uint)key.Slot;
    }

    public bool Equals(Entity other)
    {
        return Slot == other.Slot && Generation == other.Generation;
    }
}
