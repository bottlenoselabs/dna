// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct AirStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(4.5);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<SeaLevelTemperature> seaLevelTemperatures = table.GetSpan<SeaLevelTemperature>();
        ReadOnlySpan<Neighbors> neighbors = table.GetSpan<Neighbors>();
        ReadOnlySpan<AirFlow> flows = table.GetSpan<AirFlow>();
        ReadOnlySpan<AirMotion> motions = table.GetSpan<AirMotion>();
        ReadOnlySpan<PlantCover> plants = table.GetSpan<PlantCover>();
        ReadOnlySpan<Moisture> moisture = table.GetSpan<Moisture>();
        var nextMoisture = table.GetSpan<NextMoisture>();
        var wetness = table.GetSpan<Wetness>();
        var nextClouds = table.GetSpan<NextCloudCover>();
        var cloudsOfDay = table.GetSpan<CloudsOfDay>();
        for (var cell = start; cell < end; cell++)
        {
            var height = ground[cell].Height;
            var isSea = height == 0;
            var seaLevelTemperature = seaLevelTemperatures[cell].Value;
            var temperature = Climate.GetTemperature(seaLevelTemperature, height);
            var capacity = Air.GetCapacity(temperature);
            var moistureOfCell = moisture[cell].Value;
            var dryness = Math.Max(1 - (moistureOfCell / capacity), 0);
            var ice = Climate.GetIce(seaLevelTemperature, height);
            var evaporationPerDay = isSea ? Air.SeaEvaporationPerDay * (1 - ice) : Air.PlantEvaporationPerDay * plants[cell].Value;
            var evaporation = evaporationPerDay * dryness * Climate.DaysPerStep;
            var cellNeighbors = neighbors[cell];
            var movedByWind = Air.GetMoistureMovedByWind(moisture, flows[cell], cellNeighbors, moistureOfCell);
            var aroundTheCell = moisture[cellNeighbors.Left].Value + moisture[cellNeighbors.Right].Value + moisture[cellNeighbors.Below].Value + moisture[cellNeighbors.Above].Value;
            var spread = (aroundTheCell - (4 * moistureOfCell)) * Air.SpreadPerStep;
            var next = moistureOfCell + evaporation + movedByWind + spread;
            var rainStarts = motions[cell].RainStartsAt * capacity;
            var rain = Math.Max(next - rainStarts, 0) * Air.FractionOfExcessRainedPerStep;
            var moistureLeft = next - rain;
            nextMoisture[cell].Value = moistureLeft;
            var clouds = Clouds.GetCover(moistureLeft, capacity);
            nextClouds[cell].Value = clouds;
            ref var cloudsOfCellOfDay = ref cloudsOfDay[cell].Value;
            cloudsOfCellOfDay += (clouds - cloudsOfCellOfDay) / Climate.StepsPerDay;
            var rainPerDay = rain / Climate.DaysPerStep;
            ref var wetnessOfCell = ref wetness[cell].Value;
            wetnessOfCell += (rainPerDay - wetnessOfCell) * Air.WetnessChangePerStep;
        }
    }
}
