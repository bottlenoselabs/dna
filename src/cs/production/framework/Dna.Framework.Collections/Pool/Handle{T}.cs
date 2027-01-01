// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly struct Handle<T> : IEquatable<Handle<T>>, IHashKey<Handle<T>>
    where T : unmanaged
{
    internal Handle(uint pool, TableHandle<T> item)
    {
        Pool = pool;
        Item = item;
    }

    public bool IsNone => Item.IsNone;

    internal uint Pool { get; }

    internal TableHandle<T> Item { get; }

    public static bool operator ==(Handle<T> left, Handle<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Handle<T> left, Handle<T> right)
    {
        return !left.Equals(right);
    }

    static bool IHashKey<Handle<T>>.AreEqual(in Handle<T> left, in Handle<T> right)
    {
        return left.Equals(right);
    }

    static ulong IHashKey<Handle<T>>.GetHash(in Handle<T> key)
    {
        return ((ulong)key.Item.Generation << 32) | key.Item.Slot;
    }

    public bool Equals(Handle<T> other)
    {
        return Pool == other.Pool && Item == other.Item;
    }
}
