// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct CollisionEntitiesUpdating : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    private readonly EntityQuery _entitiesWithBoxes;
    private MemoryBlock _boxes;
    private MemoryBlock _entities;
    private CollisionBoxesBySize _boxesBySize;

    public CollisionEntitiesUpdating(World world)
    {
        _entitiesWithBoxes = world.Query<WorldTransform2D, CollisionBox2D>();
    }

    public void Run(World world)
    {
        var mostCount = _entitiesWithBoxes.Count;
        CollisionMemoryFunctions.Reserve<Aabb2D>(ref _boxes, mostCount);
        CollisionMemoryFunctions.Reserve<Entity>(ref _entities, mostCount);
        var boxes = _boxes.AsSpan<Aabb2D>();
        var entities = _entities.AsSpan<Entity>();
        var count = 0;
        foreach (var table in _entitiesWithBoxes)
        {
            ReadOnlySpan<WorldTransform2D> worldTransforms = table.GetSpan<WorldTransform2D>();
            ReadOnlySpan<CollisionBox2D> collisionBoxes = table.GetSpan<CollisionBox2D>();
            var entitiesOfTable = table.GetEntities();
            for (var row = 0; row < worldTransforms.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                var box = Aabb2D.Create(worldTransform.Matrix.Translation, collisionBoxes[row].HalfSize);
                var size = box.Maximum - box.Minimum;
                var hasSize = size.X > 0 && size.Y > 0 && float.IsFinite(size.X) && float.IsFinite(size.Y);
                if (worldTransform.IsHidden || !hasSize)
                {
                    continue;
                }

                boxes[count] = box;
                entities[count] = entitiesOfTable[row];
                count++;
            }
        }

        _boxesBySize.Fill(boxes[..count]);
        world.Get<CollisionEntities>().Set(_boxesBySize, _entities, count);
    }

    public void Destroy()
    {
        _boxesBySize.Destroy();
        Memory.Allocator.Free(_entities);
        Memory.Allocator.Free(_boxes);
    }
}
