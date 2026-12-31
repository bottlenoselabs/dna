// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class ClimateStep
{
    public static void Run(in EntityBatch batch, in Climate climate)
    {
        var isEvenStep = climate.IsEvenStep;
        var sunDirection = climate.SunDirectionOfStep;
        var fractionLetThroughByCarbonDioxide = climate.FractionLetThroughByCarbonDioxide;
        var moisture = batch.Read<Moisture>();
        var layerTemperatures = batch.Write<LayerTemperatures>();
        var ground = batch.Read<Ground>();
        var plants = batch.Read<PlantCover>();
        var temperaturesOfSteps = batch.Write<SeaLevelTemperature>();
        var temperatures = batch.Read<SeaLevelTemperature>();
        var neighbors = batch.Read<Neighbors>();
        var ice = batch.Write<Ice>();
        var iceOfDay = batch.Write<IceOfDay>();
        var clouds = batch.Read<CloudCover>();
        var temperaturesOfDay = batch.Write<SeaLevelTemperatureOfDay>();
        foreach (var cell in batch)
        {
            var temperature = temperatures[cell].Get(isEvenStep);
            var height = ground[cell].Height;
            var isSea = height == 0;
            var cloudsOfCell = clouds[cell].Value;
            var fractionReflectedByGround = isSea ? Climate.FractionReflectedBySea : Maths.Lerp(Climate.FractionReflectedByLand, Climate.FractionReflectedByPlants, plants[cell].Value);
            var fractionReflectedBelowClouds = Maths.Lerp(fractionReflectedByGround, Climate.FractionReflectedByIce, ice.Get(cell).Value);
            var fractionReflected = Maths.Lerp(fractionReflectedBelowClouds, Clouds.FractionReflected, cloudsOfCell);
            var watts = Sun.GetWatts(ground[cell].Center, sunDirection) * (1 - fractionReflected);
            var fractionAbsorbed = Layers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell].Get(isEvenStep), cloudsOfCell);
            watts += Layers.Exchange(ref layerTemperatures.Get(cell), temperature, fractionAbsorbed);
            watts += Climate.GetWattsFromNeighbors(
                temperatures,
                neighbors[cell],
                temperature,
                isEvenStep);
            var next = temperature + (watts * (isSea ? Climate.DegreesPerWattOfSea : Climate.DegreesPerWattOfLand));
            temperaturesOfSteps.Get(cell).SetNext(isEvenStep, next);
            var iceOfCell = Climate.GetIce(next, height);
            ice.Get(cell).Value = iceOfCell;
            ref var iceOfCellOfDay = ref iceOfDay.Get(cell).Value;
            iceOfCellOfDay += (iceOfCell - iceOfCellOfDay) / Climate.StepsPerDay;
            ref var temperatureOfDay = ref temperaturesOfDay.Get(cell).Value;
            temperatureOfDay += (next - temperatureOfDay) / Climate.StepsPerDay;
        }
    }
}
