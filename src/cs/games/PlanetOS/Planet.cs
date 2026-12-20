// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Planet
{
    private readonly World _world;
    private int _day;

    private Planet(World world)
    {
        _world = world;
    }

    public readonly ArrayFixed<float> Heights => _world.Get<Cells>().Heights;

    public readonly ReadOnlySpan<float> Ice => _world.Get<Climate>().Ice;

    public readonly ReadOnlySpan<float> IceOfDay => _world.Get<Climate>().IceOfDay;

    public readonly ReadOnlySpan<float> PlantCover => _world.Get<Plants>().Cover.AsSpan();

    public readonly ReadOnlySpan<Neighbors> Neighbors => _world.Get<Cells>().Neighbors.AsSpan();

    public readonly ReadOnlySpan<Vector3> Winds => _world.Get<Air>().Winds;

    public readonly ReadOnlySpan<float> CloudCover => _world.Get<Air>().CloudCover;

    public readonly ReadOnlySpan<float> CloudsOfDay => _world.Get<Air>().CloudsOfDay;

    public static Planet Create(uint seed)
    {
        var cells = Cells.Create(seed);
        var plants = new Plants(cells, Plants.CreateCover());
        var climate = new Climate(cells, plants.Cover);
        var air = new Air(cells);
        var totals = MeasureFirst(cells);
        var world = World.Create("Planet"u8);
        world.Set(cells);
        world.Set(plants);
        world.Set(climate);
        world.Set(air);
        world.Set(totals);
        var surface = new Surface
        {
            Heights = cells.Heights,
            Neighbors = cells.Neighbors,
            Centers = cells.Centers,
            Shares = cells.Shares,
            SeaLevelTemperatures = climate.SeaLevelTemperaturesOfDay,
            PlantCarbon = plants.Carbon,
            PlantCover = plants.Cover
        };
        world.Set(surface);
        Grazers.AddSystems(world);
        Hunters.AddSystems(world);
        return new Planet(world);
    }

    public readonly World World => _world;

    public readonly long StepCount => _world.Get<Climate>().StepCount;

    public readonly float AverageTemperature => _world.Get<Totals>().Temperature;

    public readonly float FractionOfIce => _world.Get<Totals>().Ice;

    public readonly float AverageRainPerDay => _world.Get<Totals>().Rain;

    public readonly float FractionOfLandWithPlants => _world.Get<Totals>().Land > 0 ? _world.Get<Totals>().LandWithPlants / _world.Get<Totals>().Land : 0;

    public readonly long CarbonInPlants => _world.Get<Totals>().CarbonInPlants;

    public readonly long CarbonInGrazers => _world.Get<GrazerTotals>().Carbon;

    public readonly int GrazerCount => _world.Get<GrazerTotals>().Count;

    public readonly int HungryGrazerCount => _world.Get<GrazerTotals>().HungryCount;

    public readonly int HerdCount => _world.Get<GrazerTotals>().HerdCount;

    public readonly int LargestHerdCount => _world.Get<GrazerTotals>().LargestHerdCount;

    public readonly int HunterCount => _world.Get<HunterTotals>().Count;

    public readonly long CarbonInHunters => _world.Get<HunterTotals>().Carbon;

    public readonly bool HaveHuntersArrived => _world.Get<HunterTotals>().HaveArrived;

    public readonly long CarbonInAir => Air.FirstCarbon - CarbonInPlants - CarbonInGrazers - CarbonInHunters;

    public readonly long OxygenInAir => Air.FirstOxygen + (Air.FirstCarbon - CarbonInAir);

    public readonly float AirPressure => Air.GetPressure(Air.AllTheAir);

    public readonly float CarbonDioxide => Air.GetPressure(CarbonInAir);

    public readonly float FractionOfCarbonDioxide => (float)((double)CarbonInAir / Air.AllTheAir);

    public readonly float FractionOfOxygen => (float)((double)OxygenInAir / Air.AllTheAir);

    public readonly float WholeLayers => _world.Get<Totals>().WholeLayers;

    public readonly float FractionOfClouds => _world.Get<Totals>().Clouds;

    public readonly ReadOnlySpan<int> CarbonOfCells => _world.Get<Plants>().Carbon.AsSpan();

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return _world.Get<Climate>().GetSunDirection(fractionOfStep);
    }

    public readonly float GetTemperature(int cell)
    {
        return _world.Get<Climate>().GetTemperature(cell);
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

    public int Step(int maximumCount)
    {
        ref var climate = ref _world.Get<Climate>();
        ref var air = ref _world.Get<Air>();
        ref readonly var plants = ref _world.Get<Plants>();
        var stepsLeftInDay = climate.StepsLeftInDay;
        var count = Math.Min(maximumCount, stepsLeftInDay);
        var carbonDioxide = CarbonDioxide;
        var plantsJob = default(Job);
        for (var step = 0; step < count; step++)
        {
            var airJob = air.ScheduleStep(step, climate, plants.Cover, plantsJob);
            var climateJob = climate.ScheduleStep(step, air.GetMoistureOfStep(step), air.GetCloudsOfStep(step), plantsJob);
            plantsJob = plants.ScheduleStep(step, climate, air, carbonDioxide, Jobs.Combine(airJob, climateJob));
        }

        Profiler.Begin("Air, climate and plants"u8);
        plantsJob.Wait();
        Profiler.End();
        if (count == stepsLeftInDay)
        {
            var day = new Day
            {
                Number = _day,
                FractionOfOxygen = FractionOfOxygen
            };
            _world.Set(day);
            _world.Progress();
            _day++;
            Profiler.Begin("Measure"u8);
            var measure = CreateMeasure(count);
            _world.Get<Totals>() = Jobs.ScheduleBatches<Measure, Totals>(measure, Grid.CellCount, Climate.CellsPerBatch).TakeResult();
            Profiler.End();
            climate.SetCarbonDioxide(CarbonDioxide);
            air.UpdateWind(climate.SeaLevelTemperaturesOfDay, climate.GetSunDirection(count));
        }

        climate.EndRun(count);
        air.EndRun(count);
        return count;
    }

    private static Totals MeasureFirst(in Cells cells)
    {
        var totals = default(Totals);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            var share = cells.Shares[cell];
            var height = cells.Heights[cell];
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
        ref readonly var cells = ref _world.Get<Cells>();
        ref readonly var climate = ref _world.Get<Climate>();
        ref readonly var air = ref _world.Get<Air>();
        ref readonly var plants = ref _world.Get<Plants>();
        return new Measure
        {
            Shares = cells.Shares,
            Heights = cells.Heights,
            SeaLevelTemperatures = climate.GetSeaLevelTemperatures(stepInRun),
            Ice = climate.IceOfCells,
            Wetness = air.Wetness,
            Cover = plants.Cover,
            Carbon = plants.Carbon,
            Moisture = air.GetMoistureOfStep(stepInRun),
            Clouds = air.GetCloudsOfStep(stepInRun),
            FractionLetThroughByCarbonDioxide = climate.FractionLetThroughByCarbonDioxide
        };
    }

    public void Destroy()
    {
        _world.Get<Air>().Destroy();
        _world.Get<Climate>().Destroy();
        _world.Get<Plants>().Destroy();
        _world.Get<Cells>().Destroy();
        _world.Destroy();
    }
}
