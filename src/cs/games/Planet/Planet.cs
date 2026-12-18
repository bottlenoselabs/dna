// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Planet
{
    private readonly World _world;
    private readonly PlanetCells _cells;
    private readonly PlanetPlants _plants;
    private PlanetClimate _climate;
    private PlanetAir _air;
    private PlanetGrazers _grazers;
    private PlanetTotals _totals;
    private readonly long _carbon;

    public ArrayFixed<float> Heights { get; private init; }

    public readonly ReadOnlySpan<float> Ice => _climate.Ice;

    public readonly ReadOnlySpan<float> IceOfDay => _climate.IceOfDay;

    public readonly ReadOnlySpan<float> Plants => _plants.Cover.AsSpan();

    public readonly ReadOnlySpan<PlanetNeighbors> Neighbors => _cells.Neighbors.AsSpan();

    public readonly ReadOnlySpan<Vector3> Winds => _air.Winds;

    public readonly ReadOnlySpan<float> Clouds => _air.Clouds;

    public readonly ReadOnlySpan<float> CloudsOfDay => _air.CloudsOfDay;

    private Planet(
        ArrayFixed<float> heights,
        in PlanetCells cells,
        ArrayFixed<float> cover)
    {
        Heights = heights;
        _world = World.Create("Planet"u8);
        _cells = cells;
        _plants = new PlanetPlants(heights, cells, cover);
        _climate = new PlanetClimate(heights, cells, cover);
        _air = new PlanetAir(heights, cells);
        _totals = MeasureFirst(heights, cells);
        _carbon = PlanetAir.FirstCarbon;
        var surface = _world.RegisterComponent<PlanetSurface>();
        var surfaceOfPlanet = new PlanetSurface
        {
            Heights = heights,
            Neighbors = cells.Neighbors,
            Shares = cells.Shares,
            SeaLevelTemperatures = _climate.SeaLevelTemperaturesOfDay,
            Plants = _plants.Carbon,
            Cover = _plants.Cover
        };
        _world.SetSingleton(surface, surfaceOfPlanet);
        _grazers = new PlanetGrazers(_world, surface);
    }

    public static Planet Create(uint seed)
    {
        var heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(heights, seed);
        return new Planet(heights, PlanetCells.Create(), PlanetPlants.CreateCover());
    }

    public readonly World World => _world;

    public readonly long StepCount => _climate.StepCount;

    public readonly float AverageTemperature => _totals.Temperature;

    public readonly float FractionOfIce => _totals.Ice;

    public readonly float AverageRainPerDay => _totals.Rain;

    public readonly float FractionOfLandWithPlants => _totals.Land > 0 ? _totals.LandWithPlants / _totals.Land : 0;

    public readonly long Carbon => _carbon;

    public readonly long CarbonInPlants => _totals.CarbonInPlants;

    public readonly long CarbonInGrazers => _grazers.Carbon;

    public readonly int GrazerCount => _grazers.Count;

    public readonly int HungryGrazerCount => _grazers.HungryCount;

    public readonly bool HaveGrazersArrived => _grazers.HaveArrived;

    public readonly long CarbonInAir => _carbon - _totals.CarbonInPlants - _grazers.Carbon;

    public readonly long OxygenInAir => PlanetAir.FirstOxygen + (PlanetAir.FirstCarbon - CarbonInAir);

    public readonly float AirPressure => PlanetAir.GetPressure(PlanetAir.AllTheAir);

    public readonly float CarbonDioxide => PlanetAir.GetPressure(CarbonInAir);

    public readonly float Oxygen => PlanetAir.GetPressure(OxygenInAir);

    public readonly float FractionOfCarbonDioxide => (float)((double)CarbonInAir / PlanetAir.AllTheAir);

    public readonly float FractionOfOxygen => (float)((double)OxygenInAir / PlanetAir.AllTheAir);

    public readonly float WholeLayers => _totals.WholeLayers;

    public readonly float FractionOfClouds => _totals.Clouds;

    public readonly float FractionLetThroughByCarbonDioxide => _climate.FractionLetThroughByCarbonDioxide;

    public readonly PlanetLayerTemperatures GetLayerTemperatures(int cell)
    {
        return _climate.GetLayerTemperatures(cell);
    }

    public readonly ReadOnlySpan<int> CarbonOfCells => _plants.Carbon.AsSpan();

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return _climate.GetSunDirection(fractionOfStep);
    }

    public readonly float GetTemperature(int cell)
    {
        return _climate.GetTemperature(cell);
    }

    public readonly int WriteGrazers(
        Span<Vector4> places,
        out int firstHungry)
    {
        return _grazers.WritePlaces(places, out firstHungry);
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
        var stepsLeftInDay = _climate.StepsLeftInDay;
        var count = Math.Min(maximumCount, stepsLeftInDay);
        var carbonDioxide = CarbonDioxide;
        var plantsJob = default(Job);
        for (var step = 0; step < count; step++)
        {
            var airJob = _air.ScheduleStep(step, _climate, _plants.Cover, plantsJob);
            var climateJob = _climate.ScheduleStep(step, _air.GetMoistureOfStep(step), _air.GetCloudsOfStep(step), plantsJob);
            plantsJob = _plants.ScheduleStep(step, _climate, _air, carbonDioxide, Jobs.Combine(airJob, climateJob));
        }

        if (count == stepsLeftInDay)
        {
            plantsJob.Wait();
            _grazers.LiveADay(FractionOfOxygen);
            var measure = CreateMeasure(count);
            _totals = Jobs.ScheduleBatches<PlanetMeasure, PlanetTotals>(measure, PlanetGrid.CellCount, PlanetClimate.CellsPerBatch).TakeResult();
            _climate.SetCarbonDioxide(CarbonDioxide);
            _air.UpdateWind(_climate.SeaLevelTemperaturesOfDay, _climate.GetSunDirection(count));
        }
        else
        {
            plantsJob.Wait();
        }

        _climate.EndRun(count);
        _air.EndRun(count);
        return count;
    }

    private static PlanetTotals MeasureFirst(
        ArrayFixed<float> heights,
        in PlanetCells cells)
    {
        var totals = default(PlanetTotals);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var share = cells.Shares[cell];
            var height = heights[cell];
            var seaLevelTemperature = PlanetClimate.GetFirstSeaLevelTemperature(cells.Centers[cell]);
            totals.Temperature += share * PlanetClimate.GetTemperature(seaLevelTemperature, height);
            totals.Ice += share * PlanetClimate.GetIce(seaLevelTemperature, height);
            var moisture = PlanetAir.GetFirstMoisture(PlanetClimate.GetTemperature(seaLevelTemperature, height));
            var clouds = PlanetClouds.GetCover(moisture, seaLevelTemperature, height);
            totals.WholeLayers += share * PlanetLayers.GetWholeLayers(PlanetLayers.GetFractionAbsorbed(PlanetLayers.GetFractionLetThroughByCarbonDioxide(PlanetAir.FirstCarbonDioxide), moisture, clouds));
            totals.Clouds += share * clouds;
            if (height > 0)
            {
                totals.Land += share;
            }
        }

        return totals;
    }

    private readonly PlanetMeasure CreateMeasure(int stepInRun)
    {
        return new PlanetMeasure
        {
            Shares = _cells.Shares,
            Heights = Heights,
            SeaLevelTemperatures = _climate.GetSeaLevelTemperatures(stepInRun),
            Ice = _climate.IceOfCells,
            Wetness = _air.Wetness,
            Cover = _plants.Cover,
            Carbon = _plants.Carbon,
            Moisture = _air.GetMoistureOfStep(stepInRun),
            Clouds = _air.GetCloudsOfStep(stepInRun),
            FractionLetThroughByCarbonDioxide = _climate.FractionLetThroughByCarbonDioxide
        };
    }

    public void Destroy()
    {
        _grazers.Destroy();
        _world.Destroy();
        _air.Destroy();
        _climate.Destroy();
        _plants.Destroy();
        _cells.Destroy();
        Heights.Destroy();
    }
}
