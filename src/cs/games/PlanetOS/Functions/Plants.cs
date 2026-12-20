// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Plants
{
    public const float ColdestToGrow = 0;
    public const float WarmEnough = 12;
    public const float TooHot = 40;
    public const float HottestToGrow = 50;
    public const float RainForAllCover = 2;
    public const float GrowthPerStep = Climate.DaysPerStep / DaysToGrow;
    public const float DyingPerStep = Climate.DaysPerStep / DaysToDie;
    public const float CarbonOfAllThePlanetCovered = 3e12f;
    public const float CarbonDioxideForHalfCover = 10;

    private const float DaysToGrow = 60;
    private const float DaysToDie = 20;

    internal static float GetCoverThatCanGrow(
        float temperature,
        float rainPerDay,
        float ice)
    {
        var warmth = Math.Clamp((temperature - ColdestToGrow) / (WarmEnough - ColdestToGrow), 0, 1);
        var coolness = Math.Clamp((HottestToGrow - temperature) / (HottestToGrow - TooHot), 0, 1);
        var water = Math.Clamp(rainPerDay / RainForAllCover, 0, 1);
        return warmth * coolness * water * (1 - ice);
    }

    internal static float GetCover(
        int carbon,
        float share)
    {
        return carbon / (share * CarbonOfAllThePlanetCovered);
    }

    internal static float GetCoverThatCarbonDioxideAllows(float carbonDioxide)
    {
        var pressure = Math.Max(carbonDioxide, 0);
        return pressure / (pressure + CarbonDioxideForHalfCover);
    }
}
