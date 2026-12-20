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
        var world = World.Create("Planet"u8);
        var cells = Cells.Create(world, seed);
        world.Set(cells);
        world.Set(Climate.Create());
        world.Set(new Air(cells));
        world.Set(MeasureFirst(cells));
        world.Set(default(Day));
        world.Get<Air>().Measure(cells, Sun.GetDirection(0));
        new WindStep().Run(cells.Table, 0, Grid.CellCount);
        new AirFlowStep().Run(cells.Table, 0, Grid.CellCount);
        world.AddSystem(default(AirStep), cells.Query, SystemPhase.PreUpdate);
        world.AddSystem(default(ClimateStep), cells.Query, SystemPhase.PreUpdate);
        world.AddSystem(default(PlantsStep), cells.Query, SystemPhase.PreUpdate);
        world.AddSystem(default(EndingStep), cells.Query, SystemPhase.PreUpdate);
        Grazers.AddSystems(world);
        Hunters.AddSystems(world);
        world.AddSystem(new Measuring(), SystemPhase.OnStore);
        world.AddSystem(new Blowing(), SystemPhase.OnStore);
        world.AddSystem(default(WindStep), cells.Query, SystemPhase.OnStore);
        world.AddSystem(default(AirFlowStep), cells.Query, SystemPhase.OnStore);
        return new Planet(world);
    }

    public World World => _world;

    public int Step(int maximumCount)
    {
        ref var climate = ref _world.Get<Climate>();
        ref var day = ref _world.Get<Day>();
        var count = Math.Min(maximumCount, climate.StepsLeftInDay);
        for (var step = 0; step < count; step++)
        {
            var isDayEnding = climate.StepsLeftInDay == 1;
            if (isDayEnding)
            {
                day.FractionOfOxygen = Air.GetFractionOfOxygen(_world.Get<Totals>().CarbonInAir);
            }

            _world.Progress();
            climate.EndStep();
            if (isDayEnding)
            {
                day.Number++;
            }
        }

        return count;
    }

    private static Totals MeasureFirst(in Cells cells)
    {
        var totals = default(Totals);
        var fractionLetThrough = Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide);
        foreach (ref readonly var ground in cells.Ground)
        {
            var share = ground.Share;
            var height = ground.Height;
            var seaLevelTemperature = Climate.GetFirstSeaLevelTemperature(ground.Center);
            totals.Temperature += share * Climate.GetTemperature(seaLevelTemperature, height);
            totals.Ice += share * Climate.GetIce(seaLevelTemperature, height);
            var moisture = Air.GetFirstMoisture(Climate.GetTemperature(seaLevelTemperature, height));
            var clouds = Clouds.GetCover(moisture, seaLevelTemperature, height);
            totals.WholeLayers += share * Layers.GetWholeLayers(Layers.GetFractionAbsorbed(fractionLetThrough, moisture, clouds));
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
        _world.Get<Air>().Destroy();
        _world.Destroy();
    }
}
