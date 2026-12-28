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
    private MemoryBlock _boxes;
    private MemoryBlock _entities;
    private CollisionBoxesBySize _boxesBySize;
    private CollisionHitsOfPoints _hitsOfPoints;

    public CollisionDetectionBroadphase(World world, EntityQuery points)
    {
        _entitiesWithBoxes = world.Query<WorldTransform, CollisionBox>();
        _points = points;
    }

    public void Run(World world)
    {
        var mostCount = _entitiesWithBoxes.Count;
        CollisionMemoryFunctions.Reserve<CollisionShape>(ref _boxes, mostCount);
        CollisionMemoryFunctions.Reserve<Entity>(ref _entities, mostCount);
        var boxes = _boxes.AsSpan<CollisionShape>();
        var entities = _entities.AsSpan<Entity>();
        var count = 0;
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

                boxes[count] = GetShapeInWorld(boxInEntity, box, worldTransform.Matrix);
                entities[count] = entitiesOfTable[row];
                count++;
            }
        }

        _boxesBySize.Fill(boxes[..count]);
        world.Get<CollisionEntities>().Set(
            _boxesBySize,
            _boxes,
            _entities,
            count);
        _hitsOfPoints.Prepare(_points);
        world.Get<CollisionHitsOfPoints>() = _hitsOfPoints;
    }

    public void Destroy()
    {
        _hitsOfPoints.Destroy();
        _boxesBySize.Destroy();
        Memory.Allocator.Free(_entities);
        Memory.Allocator.Free(_boxes);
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
