// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal readonly struct CollisionDetectionNarrowphase : IParallelSystem
{
    public static float BudgetShare => 0.03f;

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ref readonly var level = ref table.GetSingleton<CollisionLevel>();
        ref readonly var entities = ref table.GetSingleton<CollisionEntities>();
        ref readonly var hitsOfPoints = ref table.GetSingleton<CollisionHitsOfPoints>();
        var hits = hitsOfPoints.GetHits(table);
        var hitCounts = hitsOfPoints.GetHitCounts(table);
        ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
        var points = table.GetSpan<CollisionPoint>();
        var entitiesOfTable = table.GetEntities();
        var hasLevel = level.IsAlive;
        for (var row = start; row < end; row++)
        {
            ref readonly var worldTransform = ref worldTransforms[row];
            ref var point = ref points[row];
            var position = worldTransform.Matrix.Translation;
            var isTested = !worldTransform.IsHidden && float.IsFinite(position.X) && float.IsFinite(position.Y);
            var pathStart = point.IsPlaced ? point.Position : position;
            point.Start = pathStart;
            point.Position = position;
            point.IsPlaced = isTested;
            hitCounts[row] = 0;
            if (!isTested)
            {
                continue;
            }

            var firstHit = CollisionHitsOfPoints.MostHitsOfAPoint * row;
            var count = 0;
            var displacement = position - pathStart;
            var levelHit = default(CollisionHit);
            var isStopped = hasLevel && level.TryHitSegment(pathStart, displacement, out levelHit);
            var startToStop = isStopped ? levelHit.Position - pathStart : displacement;
            if (entities.TryHitSegment(pathStart, startToStop, out var entityHit))
            {
                entityHit.Point = entitiesOfTable[row];
                hits[firstHit] = entityHit;
                count++;
            }

            if (isStopped)
            {
                levelHit.Point = entitiesOfTable[row];
                hits[firstHit + count] = levelHit;
                count++;
            }

            hitCounts[row] = (byte)count;
        }
    }
}
