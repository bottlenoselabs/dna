// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal readonly struct EntityTableMove : IHashKey<EntityTableMove>
{
    public int Table { get; init; }

    public int Component { get; init; }

    public bool IsAdding { get; init; }

    static bool IHashKey<EntityTableMove>.AreEqual(in EntityTableMove left, in EntityTableMove right)
    {
        return left.Table == right.Table && left.Component == right.Component && left.IsAdding == right.IsAdding;
    }

    static ulong IHashKey<EntityTableMove>.GetHash(in EntityTableMove key)
    {
        var adding = key.IsAdding ? 1UL : 0UL;
        return ((ulong)(uint)key.Table << 32) | ((ulong)(uint)key.Component << 1) | adding;
    }
}
