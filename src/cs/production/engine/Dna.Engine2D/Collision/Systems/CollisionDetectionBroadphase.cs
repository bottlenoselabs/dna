// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

[NotState]
internal struct CollisionDetectionBroadphase : ISystem
{
    public static float BudgetShare => 0.006f;

    private const float SquareSlack = 1e-5f;

    private readonly EntityQuery _entitiesWithBoxes;
    private readonly EntityQuery _points;
    private readonly MemoryStack _stack;
    private ArrayFrozen<CollisionHit> _hits;

    public CollisionDetectionBroadphase(World world, EntityQuery points)
    {
        _entitiesWithBoxes = world.Query<WorldTransform, CollisionBox>();
        _points = points;
        _stack = MemoryStack.Create(Memory.Allocator);
    }

    public void Run(World world)
    {
        _stack.Clear();
        var mostCount = _entitiesWithBoxes.Count;
        var boxes = _stack.CreateArrayBounded<CollisionShape>(mostCount);
        var entities = _stack.CreateArrayBounded<Entity>(mostCount);
        foreach (var table in _entitiesWithBoxes)
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<CollisionBox> collisionBoxes = table.GetSpan<CollisionBox>();
            var entitiesOfTable = table.GetEntities();
            for (var row = 0; row < worldTransforms.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref readonly var boxInEntity = ref collisionBoxes[row].Box;
                var box = GetBoxInWorld(boxInEntity, worldTransform.Matrix);
                var hasSize = HasSize(boxInEntity) && HasSize(box);
                if (worldTransform.IsHidden || !hasSize)
                {
                    continue;
                }

                _ = boxes.Add(GetShapeInWorld(boxInEntity, box, worldTransform.Matrix));
                _ = entities.Add(entitiesOfTable[row]);
            }
        }

        world.Get<CollisionEntities>().Set(
            CollisionBoxesBySize.Create(_stack, boxes.AsSpan()),
            boxes,
            entities);
        ReserveHits(CollisionHitsOfPoints.MostHitsOfAPoint * _points.Count);
        world.Get<CollisionHitsOfPoints>() = CollisionHitsOfPoints.Create(_stack, _hits, _points);
    }

    public void Destroy()
    {
        _hits.Destroy();
        _stack.Destroy();
    }

    private void ReserveHits(int count)
    {
        if (_hits.IsAlive && _hits.Count >= count)
        {
            return;
        }

        var newCount = Math.Max(count, 2 * _hits.Count);
        _hits.Destroy();
        _hits = ArrayFrozen.Create<CollisionHit>(Memory.Allocator, newCount);
    }

    private static CollisionShape GetShapeInWorld(
        in Aabb boxInEntity,
        in Aabb boxInWorld,
        in Matrix3x2 entityToWorld)
    {
        var xAxis = new Vector2(entityToWorld.M11, entityToWorld.M12);
        var yAxis = new Vector2(entityToWorld.M21, entityToWorld.M22);
        var isAlongXAndY = xAxis.Y == 0 && yAxis.X == 0;
        var xLength = xAxis.Length();
        var yLength = yAxis.Length();
        var isSquare = MathF.Abs(Vector2.Dot(xAxis, yAxis)) <= SquareSlack * xLength * yLength;
        if (isAlongXAndY || !isSquare)
        {
            return CollisionShape.CreateBox(boxInWorld);
        }

        var centerInEntity = (boxInEntity.Minimum + boxInEntity.Maximum) / 2;
        var halfSizeInEntity = (boxInEntity.Maximum - boxInEntity.Minimum) / 2;
        var center = entityToWorld.Translation + (xAxis * centerInEntity.X) + (yAxis * centerInEntity.Y);
        var halfSize = new Vector2(halfSizeInEntity.X * xLength, halfSizeInEntity.Y * yLength);
        return CollisionShape.CreateTurnedBox(center, halfSize, xAxis / xLength);
    }

    private static Aabb GetBoxInWorld(in Aabb boxInEntity, in Matrix3x2 entityToWorld)
    {
        var xAxis = new Vector2(entityToWorld.M11, entityToWorld.M12);
        var yAxis = new Vector2(entityToWorld.M21, entityToWorld.M22);
        var entityToLeft = xAxis * boxInEntity.Minimum.X;
        var entityToRight = xAxis * boxInEntity.Maximum.X;
        var entityToBottom = yAxis * boxInEntity.Minimum.Y;
        var entityToTop = yAxis * boxInEntity.Maximum.Y;
        var entity = entityToWorld.Translation;
        return new Aabb
        {
            Minimum = entity + Vector2.Min(entityToLeft, entityToRight) + Vector2.Min(entityToBottom, entityToTop),
            Maximum = entity + Vector2.Max(entityToLeft, entityToRight) + Vector2.Max(entityToBottom, entityToTop)
        };
    }

    private static bool HasSize(in Aabb box)
    {
        var size = box.Maximum - box.Minimum;
        return size.X > 0 && size.Y > 0 && float.IsFinite(size.X) && float.IsFinite(size.Y);
    }
}
