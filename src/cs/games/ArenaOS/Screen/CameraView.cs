// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

public static class CameraView
{
    public static readonly Vector2 SmallestSize = new(768, 432);

    public static Vector2 GetSize(Vector2 gameAreaSize)
    {
        var unitsPerPixel = Math.Max(SmallestSize.X / gameAreaSize.X, SmallestSize.Y / gameAreaSize.Y);
        return gameAreaSize * unitsPerPixel;
    }

    internal static void ChooseTarget(World world, Entity localPlayer)
    {
        ref var target = ref world.Get<CameraTarget>();
        if ((target.IsSpectating || !target.Entity.IsAlive) && PlayerFunctions.IsInMatch(localPlayer))
        {
            target.Entity = localPlayer;
            target.IsSpectating = false;
        }

        if (PlayerFunctions.IsInMatch(target.Entity))
        {
            return;
        }

        var next = PlayerFunctions.FindNextInMatch(world, target.Entity);
        if (next.IsAlive)
        {
            target.Entity = next;
            target.IsSpectating = next != localPlayer;
        }
        else if (!target.Entity.IsAlive)
        {
            target.Entity = localPlayer;
        }
    }

    public static void Follow(World world, float stepFraction)
    {
        LookAt(
            ref world.Get<Camera>(),
            world,
            world.Get<CameraTarget>().Entity,
            stepFraction);
    }

    public static void UpdateShownEntity(World world, in StepClock clock)
    {
        ref var target = ref world.Get<CameraTarget>();
        if (!clock.IsPaused)
        {
            target.ShownEntity = default;
        }
        else if (StudioSelection.TryTakeShow(out var entity) && entity.Has<WorldTransform>())
        {
            target.ShownEntity = entity;
        }
    }

    public static Camera GetShown(World world, float stepFraction)
    {
        var camera = world.Get<Camera>();
        LookAt(
            ref camera,
            world,
            world.Get<CameraTarget>().ShownEntity,
            stepFraction);
        return camera;
    }

    private static void LookAt(
        ref Camera camera,
        World world,
        Entity entity,
        float stepFraction)
    {
        if (!entity.IsAlive || !entity.Has<WorldTransform>())
        {
            return;
        }

        var mapSize = MapFunctions.GetSize(world.Get<Map>());
        var farthestFromMiddle = Vector2.Max(mapSize - camera.Size, Vector2.Zero) / 2;
        var position = entity.Get<WorldTransform>().GetDrawnMatrix(stepFraction).Translation;
        camera.Position = Vector2.Clamp(position, -farthestFromMiddle, farthestFromMiddle);
    }
}
