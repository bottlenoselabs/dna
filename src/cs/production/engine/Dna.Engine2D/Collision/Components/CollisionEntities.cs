// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct CollisionEntities
{
    private CollisionBoxesBySize _boxesBySize;
    private ArrayBounded<CollisionShape> _boxes;
    private ArrayBounded<Entity> _entities;

    public readonly int Count => Boxes.Length;

    [UnscopedRef]
    public readonly ReadOnlySpan<CollisionShape> Boxes => _boxes.IsAlive ? _boxes.AsSpan() : default;

    public readonly bool TryHitSegment(
        Vector2 start,
        Vector2 displacement,
        out CollisionHit hit)
    {
        hit = default;
        var sweep = CollisionSweep.CreateForSegment(start, displacement);
        if (!_boxes.IsAlive || !_boxesBySize.TryHit(ref sweep))
        {
            return false;
        }

        var boxIndex = _boxesBySize.GetBoxIndex(sweep.HitIndex);
        hit = sweep.Hit;
        hit.Entity = _entities[boxIndex];
        return true;
    }

    internal void Set(
        in CollisionBoxesBySize boxesBySize,
        ArrayBounded<CollisionShape> boxes,
        ArrayBounded<Entity> entities)
    {
        _boxesBySize = boxesBySize;
        _boxes = boxes;
        _entities = entities;
    }
}
