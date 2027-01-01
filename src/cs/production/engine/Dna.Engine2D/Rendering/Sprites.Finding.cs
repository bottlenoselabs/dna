// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public static partial class Sprites
{
    public static Entity FindAt(
        World world,
        Vector2 position,
        Camera camera,
        float stepFraction)
    {
        if (!world.Has<SpriteImages>())
        {
            return default;
        }

        ref readonly var images = ref world.Get<SpriteImages>();
        var front = default(Entity);
        var frontOrder = 0UL;
        foreach (var table in world.Query<WorldTransform, Sprite>())
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<Sprite> sprites = table.GetSpan<Sprite>();
            var entities = table.GetEntities();
            for (var row = 0; row < sprites.Length; row++)
            {
                ref readonly var worldTransform = ref worldTransforms[row];
                ref readonly var sprite = ref sprites[row];
                var order = DrawKey.GetOrderFromFar(sprite.Blend, worldTransform.Depth, entities[row].Slot);
                var isDrawn = !worldTransform.IsHidden && images.GetGpuId(sprite.Image) != 0;
                if (!isDrawn || order < frontOrder)
                {
                    continue;
                }

                var place = new SpritePlace(
                    worldTransform,
                    sprite,
                    camera.Position,
                    stepFraction);
                if (place.Contains(position))
                {
                    front = entities[row];
                    frontOrder = order;
                }
            }
        }

        return front;
    }

    public static bool TryGetBounds(
        World world,
        Entity entity,
        Camera camera,
        float stepFraction,
        out Aabb bounds)
    {
        bounds = default;
        if (entity.IsNone)
        {
            return false;
        }

        var isFound = false;
        foreach (var table in world.Query<WorldTransform, Sprite>())
        {
            ReadOnlySpan<WorldTransform> worldTransforms = table.GetSpan<WorldTransform>();
            ReadOnlySpan<Sprite> sprites = table.GetSpan<Sprite>();
            var entities = table.GetEntities();
            for (var row = 0; row < sprites.Length; row++)
            {
                if (worldTransforms[row].IsHidden || !IsPartOf(entities[row], entity))
                {
                    continue;
                }

                var place = new SpritePlace(
                    worldTransforms[row],
                    sprites[row],
                    camera.Position,
                    stepFraction);
                var part = place.Bounds;
                bounds.Minimum = isFound ? Vector2.Min(bounds.Minimum, part.Minimum) : part.Minimum;
                bounds.Maximum = isFound ? Vector2.Max(bounds.Maximum, part.Maximum) : part.Maximum;
                isFound = true;
            }
        }

        return isFound;
    }

    private static bool IsPartOf(Entity part, Entity whole)
    {
        while (!part.IsNone && part != whole)
        {
            part = part.GetTarget<ChildOf>();
        }

        return part == whole;
    }
}
