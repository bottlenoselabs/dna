// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Plants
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

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<float> _shares;
    private readonly ArrayFixed<float> _cover;
    private readonly ArrayFixed<int> _carbon;

    public Plants(
        ArrayFixed<float> heights,
        in Cells cells,
        ArrayFixed<float> cover)
    {
        _heights = heights;
        _shares = cells.Shares;
        _cover = cover;
        _carbon = ArrayFixed.Create<int>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = _carbon.Add(0);
        }
    }

    public readonly ArrayFixed<float> Cover => _cover;

    public readonly ArrayFixed<int> Carbon => _carbon;

    public readonly Job ScheduleStep(
        int stepInRun,
        in Climate climate,
        in Air air,
        float carbonDioxide,
        Job after)
    {
        var plantsStep = new PlantsStep
        {
            CoverThatCarbonDioxideAllows = GetCoverThatCarbonDioxideAllows(carbonDioxide),
            Heights = _heights,
            Shares = _shares,
            SeaLevelTemperatures = climate.GetNextSeaLevelTemperatures(stepInRun),
            Ice = climate.IceOfCells,
            Wetness = air.Wetness,
            Carbon = _carbon,
            Cover = _cover
        };
        return Jobs.ScheduleBatches(plantsStep, Grid.CellCount, Climate.CellsPerBatch, after);
    }

    public static ArrayFixed<float> CreateCover()
    {
        var cover = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = cover.Add(0);
        }

        return cover;
    }

    public void Destroy()
    {
        _carbon.Destroy();
        _cover.Destroy();
    }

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
