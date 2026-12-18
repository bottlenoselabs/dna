// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Planet
{
    private readonly World _world;
    private readonly Cells _cells;
    private readonly Plants _plants;
    private Climate _climate;
    private Air _air;
    private int _day;
    private Totals _totals;
    private readonly long _carbon;

    public ArrayFixed<float> Heights { get; private init; }

    public readonly ReadOnlySpan<float> Ice => _climate.Ice;

    public readonly ReadOnlySpan<float> IceOfDay => _climate.IceOfDay;

    public readonly ReadOnlySpan<float> PlantCover => _plants.Cover.AsSpan();

    public readonly ReadOnlySpan<Neighbors> Neighbors => _cells.Neighbors.AsSpan();

    public readonly ReadOnlySpan<Vector3> Winds => _air.Winds;

    public readonly ReadOnlySpan<float> CloudCover => _air.CloudCover;

    public readonly ReadOnlySpan<float> CloudsOfDay => _air.CloudsOfDay;

    private Planet(
        ArrayFixed<float> heights,
        in Cells cells,
        ArrayFixed<float> cover)
    {
        Heights = heights;
        _world = World.Create("Planet"u8);
        _cells = cells;
        _plants = new Plants(heights, cells, cover);
        _climate = new Climate(heights, cells, cover);
        _air = new Air(heights, cells);
        _totals = MeasureFirst(heights, cells);
        _carbon = Air.FirstCarbon;
        var surfaceOfPlanet = new Surface
        {
            Heights = heights,
            Neighbors = cells.Neighbors,
            Shares = cells.Shares,
            SeaLevelTemperatures = _climate.SeaLevelTemperaturesOfDay,
            PlantCarbon = _plants.Carbon,
            PlantCover = _plants.Cover
        };
        _world.Set(surfaceOfPlanet);
        Grazers.AddSystems(_world);
        Hunters.AddSystems(_world);
    }

    public static Planet Create(uint seed)
    {
        var heights = ArrayFixed.Create<float>(Memory.Allocator, Grid.CellCount);
        Terrain.Fill(heights, seed);
        return new Planet(heights, Cells.Create(), Plants.CreateCover());
    }

    public readonly World World => _world;

    public readonly long StepCount => _climate.StepCount;

    public readonly float AverageTemperature => _totals.Temperature;

    public readonly float FractionOfIce => _totals.Ice;

    public readonly float AverageRainPerDay => _totals.Rain;

    public readonly float FractionOfLandWithPlants => _totals.Land > 0 ? _totals.LandWithPlants / _totals.Land : 0;

    public readonly long Carbon => _carbon;

    public readonly long CarbonInPlants => _totals.CarbonInPlants;

    public readonly long CarbonInGrazers => _world.Get<GrazerTotals>().Carbon;

    public readonly int GrazerCount => _world.Get<GrazerTotals>().Count;

    public readonly int HungryGrazerCount => _world.Get<GrazerTotals>().HungryCount;

    public readonly int HerdCount => _world.Get<GrazerTotals>().HerdCount;

    public readonly int LargestHerdCount => _world.Get<GrazerTotals>().LargestHerdCount;

    public readonly bool HaveGrazersArrived => _world.Get<GrazerTotals>().HaveArrived;

    public readonly int HunterCount => _world.Get<HunterTotals>().Count;

    public readonly long CarbonInHunters => _world.Get<HunterTotals>().Carbon;

    public readonly bool HaveHuntersArrived => _world.Get<HunterTotals>().HaveArrived;

    public readonly long CarbonInAir => _carbon - _totals.CarbonInPlants - CarbonInGrazers - CarbonInHunters;

    public readonly long OxygenInAir => Air.FirstOxygen + (Air.FirstCarbon - CarbonInAir);

    public readonly float AirPressure => Air.GetPressure(Air.AllTheAir);

    public readonly float CarbonDioxide => Air.GetPressure(CarbonInAir);

    public readonly float Oxygen => Air.GetPressure(OxygenInAir);

    public readonly float FractionOfCarbonDioxide => (float)((double)CarbonInAir / Air.AllTheAir);

    public readonly float FractionOfOxygen => (float)((double)OxygenInAir / Air.AllTheAir);

    public readonly float WholeLayers => _totals.WholeLayers;

    public readonly float FractionOfClouds => _totals.Clouds;

    public readonly float FractionLetThroughByCarbonDioxide => _climate.FractionLetThroughByCarbonDioxide;

    public readonly LayerTemperatures GetLayerTemperatures(int cell)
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

    public readonly int WriteAnimals(
        Span<Vector4> places,
        out int firstHungry,
        out int firstHunter)
    {
        return Grazers.WritePlaces(
            _world,
            places,
            out firstHungry,
            out firstHunter);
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
            var day = new Day
            {
                Number = _day,
                FractionOfOxygen = FractionOfOxygen
            };
            _world.Set(day);
            _world.Progress();
            _day++;
            var measure = CreateMeasure(count);
            _totals = Jobs.ScheduleBatches<Measure, Totals>(measure, Grid.CellCount, Climate.CellsPerBatch).TakeResult();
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

    private static Totals MeasureFirst(
        ArrayFixed<float> heights,
        in Cells cells)
    {
        var totals = default(Totals);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var share = cells.Shares[cell];
            var height = heights[cell];
            var seaLevelTemperature = Climate.GetFirstSeaLevelTemperature(cells.Centers[cell]);
            totals.Temperature += share * Climate.GetTemperature(seaLevelTemperature, height);
            totals.Ice += share * Climate.GetIce(seaLevelTemperature, height);
            var moisture = Air.GetFirstMoisture(Climate.GetTemperature(seaLevelTemperature, height));
            var clouds = Clouds.GetCover(moisture, seaLevelTemperature, height);
            totals.WholeLayers += share * Layers.GetWholeLayers(Layers.GetFractionAbsorbed(Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide), moisture, clouds));
            totals.Clouds += share * clouds;
            if (height > 0)
            {
                totals.Land += share;
            }
        }

        return totals;
    }

    private readonly Measure CreateMeasure(int stepInRun)
    {
        return new Measure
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
        _world.Destroy();
        _air.Destroy();
        _climate.Destroy();
        _plants.Destroy();
        _cells.Destroy();
        Heights.Destroy();
    }
}
