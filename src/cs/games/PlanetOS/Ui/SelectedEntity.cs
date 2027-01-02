// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class SelectedEntity
{
    private const int CornerCount = 4;
    private const float FarthestFromAnimal = 4;
    private const float AboveGround = 0.002f;
    private const float GrazerHalfWidth = 0.0075f;
    private const float HunterHalfWidth = 0.008f;

    public static void Show(
        World world,
        in PlanetImage image,
        in GpuViewport gameArea)
    {
        if (StudioSelection.TryTakeClick(out var click))
        {
            StudioSelection.Select(world, FindAt(world, image, click));
        }

        var isShown = TryGetBounds(
            world,
            StudioSelection.Entity,
            image,
            out var topLeft,
            out var bottomRight);
        if (isShown)
        {
            StudioSelection.AddOutline(topLeft, bottomRight, gameArea);
        }
    }

    public static void LookAt(Entity entity, ref Camera camera)
    {
        if (entity.Has<Place>())
        {
            camera.LookAt(entity.Get<Place>().Direction);
        }
        else if (entity.Has<Ground>())
        {
            camera.LookAt(entity.Get<Ground>().Center);
        }
    }

    private static Entity FindAt(
        World world,
        in PlanetImage image,
        Vector2 pixel)
    {
        var nearest = default(Entity);
        var nearestDistance = float.MaxValue;
        FindNearer(
            world,
            world.Query<Place, Grazer>(),
            image,
            pixel,
            ref nearest,
            ref nearestDistance);
        FindNearer(
            world,
            world.Query<Place, Hunter>(),
            image,
            pixel,
            ref nearest,
            ref nearestDistance);
        if (!nearest.IsNone)
        {
            return nearest;
        }

        ref readonly var cells = ref world.Get<Cells>();
        var isFound = Surface.TryFindCell(
            image.GetRay(pixel),
            cells.Ground,
            out var cell,
            out _);
        return isFound ? cells.Table.GetEntities()[cell] : default;
    }

    private static void FindNearer(
        World world,
        EntityQuery animals,
        in PlanetImage image,
        Vector2 pixel,
        ref Entity nearest,
        ref float nearestDistance)
    {
        var ground = world.Get<Cells>().Ground;
        foreach (var table in animals)
        {
            foreach (var animal in table.GetEntities())
            {
                var isShown = TryGetBounds(
                    world,
                    animal,
                    image,
                    out var topLeft,
                    out var bottomRight);
                if (!isShown)
                {
                    continue;
                }

                var middleToPixel = Vector2.Abs(pixel - ((topLeft + bottomRight) / 2));
                var outside = Vector2.Max(middleToPixel - ((bottomRight - topLeft) / 2), Vector2.Zero);
                var distance = middleToPixel.Length();
                var isNearer = outside.Length() <= FarthestFromAnimal * Ui.Scale && distance < nearestDistance;
                if (isNearer && image.CanSee(GetMiddle(animal.Get<Place>(), ground), ground))
                {
                    nearest = animal;
                    nearestDistance = distance;
                }
            }
        }
    }

    private static bool TryGetBounds(
        World world,
        Entity entity,
        in PlanetImage image,
        out Vector2 topLeft,
        out Vector2 bottomRight)
    {
        topLeft = default;
        bottomRight = default;
        if (entity.IsNone)
        {
            return false;
        }

        Span<Vector3> corners = stackalloc Vector3[CornerCount];
        if (entity.Has<Place>())
        {
            if (!world.Get<View>().AreGrazersShown)
            {
                return false;
            }

            var middle = GetMiddle(entity.Get<Place>(), world.Get<Cells>().Ground);
            WriteAnimal(middle, entity.Has<Hunter>() ? HunterHalfWidth : GrazerHalfWidth, corners);
        }
        else if (entity.Has<Ground>())
        {
            WriteCell(entity.Get<Ground>(), corners);
        }
        else
        {
            return false;
        }

        return image.TryGetBounds(corners, out topLeft, out bottomRight);
    }

    private static Vector3 GetMiddle(in Place place, ReadOnlySpan<Ground> ground)
    {
        return place.Direction * (Surface.GetTop(ground[place.Cell].Height) + AboveGround);
    }

    private static void WriteAnimal(
        Vector3 middle,
        float halfWidth,
        Span<Vector3> corners)
    {
        var up = Vector3.Normalize(middle);
        var notUp = Math.Abs(up.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        var across = Vector3.Normalize(Vector3.Cross(up, notUp));
        var along = Vector3.Cross(up, across);
        corners[0] = middle - ((across + along) * halfWidth);
        corners[1] = middle + ((across - along) * halfWidth);
        corners[2] = middle + ((across + along) * halfWidth);
        corners[3] = middle - ((across - along) * halfWidth);
    }

    private static void WriteCell(in Ground ground, Span<Vector3> corners)
    {
        var cell = Grid.GetCell(ground.Center);
        var top = Surface.GetTop(ground.Height);
        corners[0] = Grid.GetDirection(cell, 0, 0) * top;
        corners[1] = Grid.GetDirection(cell, 1, 0) * top;
        corners[2] = Grid.GetDirection(cell, 1, 1) * top;
        corners[3] = Grid.GetDirection(cell, 0, 1) * top;
    }
}
