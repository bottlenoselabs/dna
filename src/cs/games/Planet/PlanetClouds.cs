// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetClouds
{
    public const float FractionReflected = 0.5f;
    public const float FractionOfInfraredAbsorbed = 0.3f;

    public static float GetCover(
        float moisture,
        float capacity)
    {
        var fullness = Math.Clamp(moisture / capacity, 0, 1);
        return 1 - MathF.Sqrt(1 - fullness);
    }

    public static float GetCover(
        float moisture,
        float seaLevelTemperature,
        float height)
    {
        var temperature = PlanetClimate.GetTemperature(seaLevelTemperature, height);
        return GetCover(moisture, PlanetAir.GetCapacity(temperature));
    }
}
