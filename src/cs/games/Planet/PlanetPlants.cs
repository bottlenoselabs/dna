// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetPlants
{
    public const float ColdestToGrow = 0;
    public const float WarmEnough = 12;
    public const float TooHot = 40;
    public const float HottestToGrow = 50;
    public const float RainForAllCover = 2;
    public const float GrowthPerStep = PlanetClimate.DaysPerStep / DaysToGrow;
    public const float DyingPerStep = PlanetClimate.DaysPerStep / DaysToDie;

    private const float DaysToGrow = 60;
    private const float DaysToDie = 20;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<float> _shares;
    private readonly ArrayFixed<float> _cover;

    public PlanetPlants(
        ArrayFixed<float> heights,
        in PlanetCells cells,
        ArrayFixed<float> cover)
    {
        _heights = heights;
        _shares = cells.Shares;
        _cover = cover;
    }

    public float FractionOfLand { get; private set; }

    public readonly ArrayFixed<float> Cover => _cover;

    public readonly Job ScheduleStep(
        int stepInRun,
        in PlanetClimate climate,
        in PlanetAir air,
        Job after)
    {
        var plantsStep = new PlanetPlantsStep
        {
            Heights = _heights,
            SeaLevelTemperatures = climate.GetNextSeaLevelTemperatures(stepInRun),
            Ice = climate.IceOfCells,
            Wetness = air.Wetness,
            Cover = _cover
        };
        return Jobs.ScheduleBatches(plantsStep, PlanetGrid.CellCount, PlanetClimate.CellsPerBatch, after);
    }

    public void EndRun(bool isEndOfDay)
    {
        if (isEndOfDay)
        {
            Measure();
        }
    }

    public static ArrayFixed<float> CreateCover()
    {
        var cover = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = cover.Add(0);
        }

        return cover;
    }

    public void Destroy()
    {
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

    private void Measure()
    {
        ReadOnlySpan<float> shares = _shares.AsSpan();
        ReadOnlySpan<float> heights = _heights.AsSpan();
        ReadOnlySpan<float> cover = _cover.AsSpan();
        var land = 0f;
        var covered = 0f;
        for (var cell = 0; cell < shares.Length; cell++)
        {
            if (heights[cell] > 0)
            {
                land += shares[cell];
                covered += shares[cell] * cover[cell];
            }
        }

        FractionOfLand = land > 0 ? covered / land : 0;
    }
}
