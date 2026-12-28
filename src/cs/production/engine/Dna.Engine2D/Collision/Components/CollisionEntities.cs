// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[PublicAPI]
[NotState]
public struct CollisionEntities
{
    private CollisionBoxesBySize _boxesBySize;
    private MemoryBlock _boxes;
    private MemoryBlock _entities;

    public int Count { get; private set; }

    public readonly ReadOnlySpan<CollisionShape> Boxes => _boxes.AsSpan<CollisionShape>()[..Count];

    public readonly bool TryHitSegment(
        Vector2 start,
        Vector2 displacement,
        out CollisionHit hit)
    {
        hit = default;
        var sweep = CollisionSweep.CreateForSegment(start, displacement);
        if (!_boxesBySize.TryHit(ref sweep))
        {
            return false;
        }

        var boxIndex = _boxesBySize.GetBoxIndex(sweep.HitIndex);
        hit = sweep.Hit;
        hit.Entity = _entities.AsSpan<Entity>()[boxIndex];
        return true;
    }

    internal void Set(
        in CollisionBoxesBySize boxesBySize,
        in MemoryBlock boxes,
        in MemoryBlock entities,
        int count)
    {
        _boxesBySize = boxesBySize;
        _boxes = boxes;
        _entities = entities;
        Count = count;
    }
}
