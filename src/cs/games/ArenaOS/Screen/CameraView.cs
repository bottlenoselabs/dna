// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class CameraView
{
    public static readonly Vector2 SmallestSize = new(768, 432);

    public static Vector2 GetSize(Vector2 gameAreaSize)
    {
        var unitsPerPixel = Math.Max(SmallestSize.X / gameAreaSize.X, SmallestSize.Y / gameAreaSize.Y);
        return gameAreaSize * unitsPerPixel;
    }
}
