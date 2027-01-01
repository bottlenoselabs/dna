// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Surface
{
    private const float LowestLand = 1.004f;
    private const float LandHeight = 0.09f;
    private const float HighestLand = LowestLand + LandHeight;
    private const float StepDistance = 0.001f;
    private const int MaximumStepCount = 900;

    public static float GetTop(float height)
    {
        return height > 0 ? LowestLand + (height * LandHeight) : 1;
    }

    public static bool TryFindCell(
        in Ray ray,
        ReadOnlySpan<Ground> ground,
        out int cell,
        out float distance)
    {
        cell = 0;
        if (!ray.TryHit(new Sphere(Vector3.Zero, HighestLand), out distance))
        {
            return false;
        }

        for (var step = 0; step < MaximumStepCount; step++)
        {
            var point = ray.GetPoint(distance);
            cell = Grid.GetCell(point);
            if (point.Length() <= GetTop(ground[cell].Height))
            {
                return true;
            }

            distance += StepDistance;
        }

        return false;
    }
}
