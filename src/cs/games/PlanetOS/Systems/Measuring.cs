// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Measuring : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.3);

    public void Run(World world)
    {
        ref readonly var cells = ref world.Get<Cells>();
        ref var climate = ref world.Get<Climate>();
        ref readonly var air = ref world.Get<Air>();
        ref readonly var plants = ref world.Get<Plants>();
        var measure = new Measure
        {
            Shares = cells.Shares,
            Heights = cells.Heights,
            SeaLevelTemperatures = climate.SeaLevelTemperaturesOfCells,
            Ice = climate.IceOfCells,
            Wetness = air.Wetness,
            Cover = plants.Cover,
            Carbon = plants.Carbon,
            Moisture = air.MoistureOfCells,
            Clouds = air.CloudsOfCells,
            FractionLetThroughByCarbonDioxide = climate.FractionLetThroughByCarbonDioxide
        };
        ref var totals = ref world.Get<Totals>();
        totals = Jobs.ScheduleBatches<Measure, Totals>(measure, Grid.CellCount, Climate.CellsPerBatch).TakeResult();
        var carbonInAnimals = world.Get<GrazerTotals>().Carbon + world.Get<HunterTotals>().Carbon;
        totals.CarbonInAir = Air.FirstCarbon - totals.CarbonInPlants - carbonInAnimals;
        climate.SetCarbonDioxide(Air.GetPressure(totals.CarbonInAir));
    }

    public void Destroy()
    {
    }
}
