// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct CollisionDetectionNarrowphase : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.5);

    private const int MostHitsOfAPoint = 2;

    private readonly EntityQuery _points;
    private MemoryBlock _hits;

    public CollisionDetectionNarrowphase(World world)
    {
        _points = world.Query<WorldTransform2D, CollisionPoint2D>();
    }

    public void Run(World world)
    {
        CollisionMemoryFunctions.Reserve<CollisionHit>(ref _hits, MostHitsOfAPoint * _points.Count);
        var hits = _hits.AsSpan<CollisionHit>();
        var count = 0;
        ref readonly var level = ref world.Get<CollisionLevel>();
        ref readonly var entities = ref world.Get<CollisionEntities>();
        foreach (var table in _points)
        {
            ReadOnlySpan<WorldTransform2D> worldTransforms = table.GetSpan<WorldTransform2D>();
            var points = table.GetSpan<CollisionPoint2D>();
            var entitiesOfTable = table.GetEntities();
            for (var row = 0; row < points.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref var point = ref points[row];
                var position = worldTransform.Matrix.Translation;
                var isTested = !worldTransform.IsHidden && float.IsFinite(position.X) && float.IsFinite(position.Y);
                var start = point.IsPlaced ? point.Position : position;
                point.Start = start;
                point.Position = position;
                point.IsPlaced = isTested;
                if (!isTested)
                {
                    continue;
                }

                var displacement = position - start;
                var levelHit = default(CollisionHit);
                var isStopped = level.IsAlive && level.TryHitSegment(start, displacement, out levelHit);
                var startToStop = isStopped ? levelHit.Position - start : displacement;
                if (entities.TryHitSegment(start, startToStop, out var entityHit))
                {
                    entityHit.Point = entitiesOfTable[row];
                    hits[count] = entityHit;
                    count++;
                }

                if (isStopped)
                {
                    levelHit.Point = entitiesOfTable[row];
                    hits[count] = levelHit;
                    count++;
                }
            }
        }

        world.Get<CollisionHits>().Set(_hits, count);
    }

    public void Destroy()
    {
        Memory.Allocator.Free(_hits);
    }
}
