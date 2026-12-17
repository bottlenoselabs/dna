// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Planet
{
    private PlanetCells _cells;
    private PlanetPlants _plants;
    private PlanetClimate _climate;
    private PlanetAir _air;

    public ArrayFixed<float> Heights { get; private init; }

    public readonly ReadOnlySpan<float> Ice => _climate.Ice;

    public readonly ReadOnlySpan<float> IceOfDay => _climate.IceOfDay;

    public readonly ReadOnlySpan<float> Plants => _plants.Cover.AsSpan();

    public static Planet Create(uint seed)
    {
        var heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(heights, seed);
        var cells = PlanetCells.Create();
        var plants = PlanetPlants.CreateCover();
        return new Planet
        {
            Heights = heights,
            _cells = cells,
            _plants = new PlanetPlants(heights, cells, plants),
            _climate = new PlanetClimate(heights, cells, plants),
            _air = new PlanetAir(heights, cells)
        };
    }

    public readonly long StepCount => _climate.StepCount;

    public readonly float AverageTemperature => _climate.AverageTemperature;

    public readonly float FractionOfIce => _climate.FractionOfIce;

    public readonly float AverageRainPerDay => _air.AverageRainPerDay;

    public readonly float FractionOfLandWithPlants => _plants.FractionOfLand;

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return _climate.GetSunDirection(fractionOfStep);
    }

    public readonly float GetTemperature(int cell)
    {
        return _climate.GetTemperature(cell);
    }

    public readonly float GetRainPerDay(int cell)
    {
        return _air.Wetness[cell];
    }

    public void Step()
    {
        _ = Step(1);
    }

    public int Step(int maximumCount)
    {
        var count = Math.Min(maximumCount, _climate.StepsLeftInDay);
        var plantsJob = default(Job);
        for (var step = 0; step < count; step++)
        {
            var airJob = _air.ScheduleStep(step, _climate, _plants.Cover, plantsJob);
            var climateJob = _climate.ScheduleStep(step, plantsJob);
            plantsJob = _plants.ScheduleStep(step, _climate, _air, Jobs.Combine(airJob, climateJob));
        }

        plantsJob.Wait();
        var isEndOfDay = _climate.EndRun(count);
        _air.EndRun(count, isEndOfDay);
        _plants.EndRun(isEndOfDay);
        return count;
    }

    public void Destroy()
    {
        _air.Destroy();
        _climate.Destroy();
        _plants.Destroy();
        _cells.Destroy();
        Heights.Destroy();
    }
}
