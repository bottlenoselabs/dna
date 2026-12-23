// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class AirStep
{
    public static void Run(
        in EntityTable table,
        int start,
        int end,
        bool isEvenStep)
    {
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<SeaLevelTemperature> seaLevelTemperatures = table.GetSpan<SeaLevelTemperature>();
        ReadOnlySpan<Neighbors> neighbors = table.GetSpan<Neighbors>();
        ReadOnlySpan<AirFlow> flows = table.GetSpan<AirFlow>();
        ReadOnlySpan<AirMotion> motions = table.GetSpan<AirMotion>();
        ReadOnlySpan<PlantCover> plants = table.GetSpan<PlantCover>();
        var moistureOfSteps = table.GetSpan<Moisture>();
        ReadOnlySpan<Moisture> moisture = moistureOfSteps;
        var wetness = table.GetSpan<Wetness>();
        var clouds = table.GetSpan<CloudCover>();
        var cloudsOfDay = table.GetSpan<CloudsOfDay>();
        for (var cell = start; cell < end; cell++)
        {
            var height = ground[cell].Height;
            var isSea = height == 0;
            var seaLevelTemperature = seaLevelTemperatures[cell].Get(isEvenStep);
            var temperature = Climate.GetTemperature(seaLevelTemperature, height);
            var capacity = Air.GetCapacity(temperature);
            var moistureOfCell = moisture[cell].Get(isEvenStep);
            var dryness = Math.Max(1 - (moistureOfCell / capacity), 0);
            var ice = Climate.GetIce(seaLevelTemperature, height);
            var evaporationPerDay = isSea ? Air.SeaEvaporationPerDay * (1 - ice) : Air.PlantEvaporationPerDay * plants[cell].Value;
            var evaporation = evaporationPerDay * dryness * Climate.DaysPerStep;
            var cellNeighbors = neighbors[cell];
            var movedByWind = Air.GetMoistureMovedByWind(
                moisture,
                flows[cell],
                cellNeighbors,
                moistureOfCell,
                isEvenStep);
            var aroundTheCell = moisture[cellNeighbors.Left].Get(isEvenStep) + moisture[cellNeighbors.Right].Get(isEvenStep) + moisture[cellNeighbors.Below].Get(isEvenStep) + moisture[cellNeighbors.Above].Get(isEvenStep);
            var spread = (aroundTheCell - (4 * moistureOfCell)) * Air.SpreadPerStep;
            var next = moistureOfCell + evaporation + movedByWind + spread;
            var rainStarts = motions[cell].RainStartsAt * capacity;
            var rain = Maths.MaxBranchless(next - rainStarts, 0) * Air.FractionOfExcessRainedPerStep;
            var moistureLeft = next - rain;
            moistureOfSteps[cell].SetNext(isEvenStep, moistureLeft);
            var cloudCover = Clouds.GetCover(moistureLeft, capacity);
            clouds[cell].Value = cloudCover;
            ref var cloudsOfCellOfDay = ref cloudsOfDay[cell].Value;
            cloudsOfCellOfDay += (cloudCover - cloudsOfCellOfDay) / Climate.StepsPerDay;
            var rainPerDay = rain / Climate.DaysPerStep;
            ref var wetnessOfCell = ref wetness[cell].Value;
            wetnessOfCell += (rainPerDay - wetnessOfCell) * Air.WetnessChangePerStep;
        }
    }
}
