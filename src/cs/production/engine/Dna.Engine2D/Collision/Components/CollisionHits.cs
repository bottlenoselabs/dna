// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct CollisionHits
{
    private ArrayFrozen<CollisionHit> _hits;
    private int _count;

    public readonly int Count => _hits.IsAlive ? _count : 0;

    [UnscopedRef]
    public readonly ReadOnlySpan<CollisionHit> AsSpan()
    {
        return _hits.IsAlive ? _hits.AsSpan()[.._count] : default;
    }

    internal void Set(ArrayFrozen<CollisionHit> hits, int count)
    {
        _hits = hits;
        _count = count;
    }
}
