// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetTerrain
{
    private const float FractionSea = 0.62f;
    private const float FirstFrequency = 1.6f;
    private const int LayerCount = 5;

    private static readonly Quaternion TurnPerLayer = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1, 2, 3)), 1);

    public static void Fill(ArrayFixed<float> heights, uint seed)
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = heights.Add(GetRoughHeight(PlanetGrid.GetCenter(cell), seed));
        }

        var seaLevel = GetSeaLevel(heights, out var highest);
        for (var cell = 0; cell < heights.Count; cell++)
        {
            heights[cell] = Math.Max((heights[cell] - seaLevel) / (highest - seaLevel), 0);
        }
    }

    private static float GetRoughHeight(Vector3 direction, uint seed)
    {
        var height = 0f;
        var turned = direction;
        var frequency = FirstFrequency;
        var strength = 0.5f;
        for (var layer = 0u; layer < LayerCount; layer++)
        {
            turned = Vector3.Transform(turned, TurnPerLayer);
            height += strength * PlanetNoise.GetValue(turned * frequency, seed + layer);
            frequency *= 2;
            strength /= 2;
        }

        return height;
    }

    private static float GetSeaLevel(ArrayFixed<float> heights, out float highest)
    {
        var sorted = ArrayFixed.Create<float>(Memory.Allocator, heights.Count);
        for (var cell = 0; cell < heights.Count; cell++)
        {
            _ = sorted.Add(heights[cell]);
        }

        sorted.AsSpan().Sort();
        highest = sorted[sorted.Count - 1];
        var seaLevel = sorted[(int)(sorted.Count * FractionSea)];
        sorted.Destroy();
        return seaLevel;
    }
}
