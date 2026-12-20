// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Measuring : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.3);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    private const int CellsPerPartialSum = 512;

    public void Run(World world)
    {
        ref readonly var cells = ref world.Get<Cells>();
        ref var climate = ref world.Get<Climate>();
        ref var totals = ref world.Get<Totals>();
        var fractionLetThroughByCarbonDioxide = climate.FractionLetThroughByCarbonDioxide;
        totals = Measure(cells.Table, 0, fractionLetThroughByCarbonDioxide);
        for (var start = CellsPerPartialSum; start < Grid.CellCount; start += CellsPerPartialSum)
        {
            Add(ref totals, Measure(cells.Table, start, fractionLetThroughByCarbonDioxide));
        }

        var carbonInAnimals = world.Get<GrazerTotals>().Carbon + world.Get<HunterTotals>().Carbon;
        totals.CarbonInAir = Air.FirstCarbon - totals.CarbonInPlants - carbonInAnimals;
        climate.SetCarbonDioxide(Air.GetPressure(totals.CarbonInAir));
    }

    public void Destroy()
    {
    }

    private static Totals Measure(
        in EntityTable table,
        int start,
        float fractionLetThroughByCarbonDioxide)
    {
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<SeaLevelTemperature> seaLevelTemperatures = table.GetSpan<SeaLevelTemperature>();
        ReadOnlySpan<Ice> ice = table.GetSpan<Ice>();
        ReadOnlySpan<Wetness> wetness = table.GetSpan<Wetness>();
        ReadOnlySpan<PlantCover> cover = table.GetSpan<PlantCover>();
        ReadOnlySpan<PlantCarbon> carbon = table.GetSpan<PlantCarbon>();
        ReadOnlySpan<Moisture> moisture = table.GetSpan<Moisture>();
        ReadOnlySpan<CloudCover> clouds = table.GetSpan<CloudCover>();
        var end = Math.Min(start + CellsPerPartialSum, Grid.CellCount);
        var totals = default(Totals);
        for (var cell = start; cell < end; cell++)
        {
            var share = ground[cell].Share;
            var height = ground[cell].Height;
            var cloudsOfCell = clouds[cell].Value;
            totals.Temperature += share * Climate.GetTemperature(seaLevelTemperatures[cell].Value, height);
            totals.Ice += share * ice[cell].Value;
            totals.Rain += share * wetness[cell].Value;
            totals.WholeLayers += share * Layers.GetWholeLayers(Layers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell].Value, cloudsOfCell));
            totals.Clouds += share * cloudsOfCell;
            if (height > 0)
            {
                totals.Land += share;
                totals.LandWithPlants += share * cover[cell].Value;
            }

            totals.CarbonInPlants += carbon[cell].Value;
        }

        return totals;
    }

    private static void Add(
        ref Totals totals,
        in Totals part)
    {
        totals.Temperature += part.Temperature;
        totals.Ice += part.Ice;
        totals.Rain += part.Rain;
        totals.Land += part.Land;
        totals.LandWithPlants += part.LandWithPlants;
        totals.WholeLayers += part.WholeLayers;
        totals.Clouds += part.Clouds;
        totals.CarbonInPlants += part.CarbonInPlants;
    }
}
