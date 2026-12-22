// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal readonly struct CameraFollowing : ISystem
{
    public void Run(World world)
    {
        var target = world.Get<CameraTarget>().Entity;
        if (!target.IsAlive || !target.Has<WorldTransform>())
        {
            return;
        }

        ref var camera = ref world.Get<Camera>();
        var arenaSize = new Vector2(Arena.Width, Arena.Height);
        var farthestFromMiddle = Vector2.Max(arenaSize - camera.Size, Vector2.Zero) / 2;
        var targetPosition = target.Get<WorldTransform>().Matrix.Translation;
        camera.Position = Vector2.Clamp(targetPosition, -farthestFromMiddle, farthestFromMiddle);
    }

    public void Destroy()
    {
    }
}
