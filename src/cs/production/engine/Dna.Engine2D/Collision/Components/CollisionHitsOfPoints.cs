// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
[NotState]
internal struct CollisionHitsOfPoints
{
    public const int MostHitsOfAPoint = 2;

    private ArrayFrozen<CollisionHit> _hits;
    private ArrayFrozen<byte> _hitCounts;
    private ArrayBounded<CollisionPointTable> _tables;

    public static CollisionHitsOfPoints Create(
        MemoryStack stack,
        ArrayFrozen<CollisionHit> hits,
        EntityQuery points)
    {
        var tableCount = 0;
        foreach (var table in points)
        {
            tableCount++;
        }

        var hitsOfPoints = new CollisionHitsOfPoints
        {
            _hits = hits,
            _hitCounts = stack.CreateArrayFrozen<byte>(points.Count),
            _tables = stack.CreateArrayBounded<CollisionPointTable>(tableCount)
        };
        var firstPoint = 0;
        foreach (var table in points)
        {
            var pointTable = new CollisionPointTable
            {
                FirstEntity = table.GetEntities()[0],
                FirstPoint = firstPoint
            };
            _ = hitsOfPoints._tables.Add(pointTable);
            firstPoint += table.Count;
        }

        return hitsOfPoints;
    }

    [UnscopedRef]
    public readonly Span<CollisionHit> GetHits(ReadOnlySpan<Entity> entitiesOfTable)
    {
        return _hits.AsSpan().Slice(MostHitsOfAPoint * FindFirstPoint(entitiesOfTable), MostHitsOfAPoint * entitiesOfTable.Length);
    }

    [UnscopedRef]
    public readonly Span<byte> GetHitCounts(ReadOnlySpan<Entity> entitiesOfTable)
    {
        return _hitCounts.AsSpan().Slice(FindFirstPoint(entitiesOfTable), entitiesOfTable.Length);
    }

    public readonly ArrayFrozen<CollisionHit> Gather(out int count)
    {
        var hits = _hits.AsSpan();
        ReadOnlySpan<byte> hitCounts = _hitCounts.AsSpan();
        count = 0;
        for (var point = 0; point < hitCounts.Length; point++)
        {
            for (var i = 0; i < hitCounts[point]; i++)
            {
                hits[count] = hits[(MostHitsOfAPoint * point) + i];
                count++;
            }
        }

        return _hits;
    }

    private readonly int FindFirstPoint(ReadOnlySpan<Entity> entitiesOfTable)
    {
        var firstEntity = entitiesOfTable[0];
        ReadOnlySpan<CollisionPointTable> tables = _tables.AsSpan();
        var index = 0;
        while (tables[index].FirstEntity != firstEntity)
        {
            index++;
        }

        return tables[index].FirstPoint;
    }
}
