// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class PlayerCamera
{
    private static readonly Vector2 SmallestView = new(768, 432);

    public static Camera Create(Vector2 playerPosition, Vector2 gameAreaSize)
    {
        var unitsPerPixel = Math.Max(SmallestView.X / gameAreaSize.X, SmallestView.Y / gameAreaSize.Y);
        var viewSize = gameAreaSize * unitsPerPixel;
        var arenaSize = new Vector2(Arena.Width, Arena.Height);
        var farthestFromMiddle = Vector2.Max(arenaSize - viewSize, Vector2.Zero) / 2;
        return new Camera
        {
            Position = Vector2.Clamp(playerPosition, -farthestFromMiddle, farthestFromMiddle),
            Size = viewSize
        };
    }
}
