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
        if ((target.IsSpectating || !target.Entity.IsAlive) && PlayerFunctions.IsInArena(localPlayer))
        {
            target.Entity = localPlayer;
            target.IsSpectating = false;
        }

        if (PlayerFunctions.IsInArena(target.Entity))
        {
            return;
        }

        var next = PlayerFunctions.FindNextInArena(world, target.Entity);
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
        var target = world.Get<CameraTarget>().Entity;
        if (!target.IsAlive || !target.Has<WorldTransform>())
        {
            return;
        }

        ref var camera = ref world.Get<Camera>();
        var arenaSize = MapFunctions.GetSize(world.Get<Map>());
        var farthestFromMiddle = Vector2.Max(arenaSize - camera.Size, Vector2.Zero) / 2;
        var targetPosition = target.Get<WorldTransform>().GetDrawnMatrix(stepFraction).Translation;
        camera.Position = Vector2.Clamp(targetPosition, -farthestFromMiddle, farthestFromMiddle);
    }
}
