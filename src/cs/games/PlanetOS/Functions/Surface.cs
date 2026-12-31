// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Surface
{
    private const float LowestLand = 1.004f;
    private const float LandHeight = 0.09f;
    private const float HighestLand = LowestLand + LandHeight;
    private const int LayerCount = 32;

    public static bool TryFindCell(
        in Ray ray,
        ReadOnlySpan<Ground> ground,
        out int cell)
    {
        for (var layer = LayerCount; layer >= 0; layer--)
        {
            var radius = 1 + ((HighestLand - 1) * layer / LayerCount);
            if (!ray.TryHit(new Sphere(Vector3.Zero, radius), out var distance))
            {
                break;
            }

            cell = Grid.GetCell(ray.GetPoint(distance));
            if (GetTop(ground[cell].Height) >= radius)
            {
                return true;
            }
        }

        cell = 0;
        return false;
    }

    private static float GetTop(float height)
    {
        return height > 0 ? LowestLand + (height * LandHeight) : 1;
    }
}
