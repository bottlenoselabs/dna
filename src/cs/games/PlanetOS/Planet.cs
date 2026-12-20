// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Planet
{
    private readonly World _world;

    private Planet(World world)
    {
        _world = world;
    }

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
        world.Set(default(Day));
        Grazers.AddSystems(world);
        Hunters.AddSystems(world);
        world.AddSystem(new Measuring(), SystemPhase.OnStore);
        world.AddSystem(new Blowing(), SystemPhase.OnStore);
        return new Planet(world);
    }

    public World World => _world;

    public int Step(int maximumCount)
    {
        ref var climate = ref _world.Get<Climate>();
        ref var air = ref _world.Get<Air>();
        ref readonly var plants = ref _world.Get<Plants>();
        ref readonly var totals = ref _world.Get<Totals>();
        var stepsLeftInDay = climate.StepsLeftInDay;
        var count = Math.Min(maximumCount, stepsLeftInDay);
        var carbonDioxide = Air.GetPressure(totals.CarbonInAir);
        var plantsJob = default(Job);
        for (var step = 0; step < count; step++)
        {
            var airJob = air.ScheduleStep(step, climate, plants.Cover, plantsJob);
            var climateJob = climate.ScheduleStep(step, air.GetMoistureOfStep(step), air.GetCloudsOfStep(step), plantsJob);
            plantsJob = plants.ScheduleStep(step, climate, air, carbonDioxide, Jobs.Combine(airJob, climateJob));
        }

        Profiler.Begin("Air, climate and plants"u8, TimeSpan.FromMilliseconds(9));
        plantsJob.Wait();
        Profiler.End();
        climate.EndRun(count);
        air.EndRun(count);
        if (count == stepsLeftInDay)
        {
            ref var day = ref _world.Get<Day>();
            day.FractionOfOxygen = Air.GetFractionOfOxygen(totals.CarbonInAir);
            _world.Progress();
            day.Number++;
        }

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

        totals.CarbonInAir = Air.FirstCarbon;
        return totals;
    }

    public void Destroy()
    {
        _world.Get<Grazing>().Destroy();
        _world.Get<Air>().Destroy();
        _world.Get<Climate>().Destroy();
        _world.Get<Plants>().Destroy();
        _world.Get<Cells>().Destroy();
        _world.Destroy();
    }
}
