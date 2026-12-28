// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct CollisionHits
{
    private MemoryBlock _hits;

    public int Count { get; private set; }

    public readonly ReadOnlySpan<CollisionHit> AsSpan()
    {
        return _hits.AsSpan<CollisionHit>()[..Count];
    }

    internal void Set(in MemoryBlock hits, int count)
    {
        _hits = hits;
        Count = count;
    }
}
