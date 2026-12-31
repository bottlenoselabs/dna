// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class AirStep
{
    public static void Run(in EntityBatch batch, bool isEvenStep)
    {
        var ground = batch.Read<Ground>();
        var seaLevelTemperatures = batch.Read<SeaLevelTemperature>();
        var neighbors = batch.Read<Neighbors>();
        var flows = batch.Read<AirFlow>();
        var motions = batch.Read<AirMotion>();
        var plants = batch.Read<PlantCover>();
        var moisture = batch.Read<Moisture>();
        var moistureOfSteps = batch.Write<Moisture>();
        var wetness = batch.Write<Wetness>();
        var clouds = batch.Write<CloudCover>();
        var cloudsOfDay = batch.Write<CloudsOfDay>();
        foreach (var cell in batch)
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
            var moistureOfLeft = moisture[cellNeighbors.Left].Get(isEvenStep);
            var moistureOfRight = moisture[cellNeighbors.Right].Get(isEvenStep);
            var moistureOfBelow = moisture[cellNeighbors.Below].Get(isEvenStep);
            var moistureOfAbove = moisture[cellNeighbors.Above].Get(isEvenStep);
            ref readonly var flow = ref flows[cell];
            var comingIn = (flow.InFromLeft * moistureOfLeft) + (flow.InFromRight * moistureOfRight) + (flow.InFromBelow * moistureOfBelow) + (flow.InFromAbove * moistureOfAbove);
            var movedByWind = comingIn - (flow.Out * moistureOfCell);
            var aroundTheCell = moistureOfLeft + moistureOfRight + moistureOfBelow + moistureOfAbove;
            var spread = (aroundTheCell - (4 * moistureOfCell)) * Air.SpreadPerStep;
            var next = moistureOfCell + evaporation + movedByWind + spread;
            var rainStarts = motions[cell].RainStartsAt * capacity;
            var rain = Maths.MaxBranchless(next - rainStarts, 0) * Air.FractionOfExcessRainedPerStep;
            var moistureLeft = next - rain;
            moistureOfSteps.Get(cell).SetNext(isEvenStep, moistureLeft);
            var cloudCover = Clouds.GetCover(moistureLeft, capacity);
            clouds.Get(cell).Value = cloudCover;
            ref var cloudsOfCellOfDay = ref cloudsOfDay.Get(cell).Value;
            cloudsOfCellOfDay += (cloudCover - cloudsOfCellOfDay) / Climate.StepsPerDay;
            var rainPerDay = rain / Climate.DaysPerStep;
            ref var wetnessOfCell = ref wetness.Get(cell).Value;
            wetnessOfCell += (rainPerDay - wetnessOfCell) * Air.WetnessChangePerStep;
        }
    }
}
