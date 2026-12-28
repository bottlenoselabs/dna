// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[AllowCopy]
[NotState]
internal struct CollisionHitsOfPoints
{
    public const int MostHitsOfAPoint = 2;

    private MemoryBlock _hits;
    private MemoryBlock _hitCounts;
    private MemoryBlock _tables;
    private int _pointCount;
    private int _tableCount;

    public void Prepare(EntityQuery points)
    {
        _pointCount = points.Count;
        CollisionMemoryFunctions.Reserve<CollisionHit>(ref _hits, MostHitsOfAPoint * _pointCount);
        CollisionMemoryFunctions.Reserve<byte>(ref _hitCounts, _pointCount);
        _tableCount = 0;
        foreach (var table in points)
        {
            _tableCount++;
        }

        CollisionMemoryFunctions.Reserve<CollisionPointTable>(ref _tables, _tableCount);
        var tables = _tables.AsSpan<CollisionPointTable>();
        var tableIndex = 0;
        var firstPoint = 0;
        foreach (var table in points)
        {
            tables[tableIndex].FirstEntity = table.GetEntities()[0];
            tables[tableIndex].FirstPoint = firstPoint;
            tableIndex++;
            firstPoint += table.Count;
        }
    }

    public readonly Span<CollisionHit> GetHits(in EntityTable table)
    {
        return _hits.AsSpan<CollisionHit>().Slice(MostHitsOfAPoint * FindFirstPoint(table), MostHitsOfAPoint * table.Count);
    }

    public readonly Span<byte> GetHitCounts(in EntityTable table)
    {
        return _hitCounts.AsSpan<byte>().Slice(FindFirstPoint(table), table.Count);
    }

    public readonly MemoryBlock Gather(out int count)
    {
        var hits = _hits.AsSpan<CollisionHit>();
        ReadOnlySpan<byte> hitCounts = _hitCounts.AsSpan<byte>()[.._pointCount];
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

    public void Destroy()
    {
        Memory.Allocator.Free(_tables);
        Memory.Allocator.Free(_hitCounts);
        Memory.Allocator.Free(_hits);
        this = default;
    }

    private readonly int FindFirstPoint(in EntityTable table)
    {
        var firstEntity = table.GetEntities()[0];
        ReadOnlySpan<CollisionPointTable> tables = _tables.AsSpan<CollisionPointTable>()[.._tableCount];
        var index = 0;
        while (tables[index].FirstEntity != firstEntity)
        {
            index++;
        }

        return tables[index].FirstPoint;
    }
}
