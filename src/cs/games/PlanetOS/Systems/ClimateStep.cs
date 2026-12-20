// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct ClimateStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(2.5);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ref readonly var climate = ref table.GetSingleton<Climate>();
        var sunDirection = climate.SunDirectionOfStep;
        var fractionLetThroughByCarbonDioxide = climate.FractionLetThroughByCarbonDioxide;
        ReadOnlySpan<Moisture> moisture = table.GetSpan<Moisture>();
        var layerTemperatures = table.GetSpan<LayerTemperatures>();
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<PlantCover> plants = table.GetSpan<PlantCover>();
        ReadOnlySpan<SeaLevelTemperature> temperatures = table.GetSpan<SeaLevelTemperature>();
        ReadOnlySpan<Neighbors> neighbors = table.GetSpan<Neighbors>();
        var nextTemperatures = table.GetSpan<NextSeaLevelTemperature>();
        var ice = table.GetSpan<Ice>();
        var iceOfDay = table.GetSpan<IceOfDay>();
        ReadOnlySpan<CloudCover> clouds = table.GetSpan<CloudCover>();
        var temperaturesOfDay = table.GetSpan<SeaLevelTemperatureOfDay>();
        for (var cell = start; cell < end; cell++)
        {
            var temperature = temperatures[cell].Value;
            var height = ground[cell].Height;
            var isSea = height == 0;
            var cloudsOfCell = clouds[cell].Value;
            var fractionReflectedByGround = isSea ? Climate.FractionReflectedBySea : float.Lerp(Climate.FractionReflectedByLand, Climate.FractionReflectedByPlants, plants[cell].Value);
            var fractionReflectedBelowClouds = float.Lerp(fractionReflectedByGround, Climate.FractionReflectedByIce, ice[cell].Value);
            var fractionReflected = float.Lerp(fractionReflectedBelowClouds, Clouds.FractionReflected, cloudsOfCell);
            var watts = Sun.GetWatts(ground[cell].Center, sunDirection) * (1 - fractionReflected);
            var fractionAbsorbed = Layers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell].Value, cloudsOfCell);
            watts += Layers.Exchange(ref layerTemperatures[cell], temperature, fractionAbsorbed);
            watts += Climate.GetWattsFromNeighbors(temperatures, neighbors[cell], temperature);
            var next = temperature + (watts * (isSea ? Climate.DegreesPerWattOfSea : Climate.DegreesPerWattOfLand));
            nextTemperatures[cell].Value = next;
            var iceOfCell = Climate.GetIce(next, height);
            ice[cell].Value = iceOfCell;
            ref var iceOfCellOfDay = ref iceOfDay[cell].Value;
            iceOfCellOfDay += (iceOfCell - iceOfCellOfDay) / Climate.StepsPerDay;
            ref var temperatureOfDay = ref temperaturesOfDay[cell].Value;
            temperatureOfDay += (next - temperatureOfDay) / Climate.StepsPerDay;
        }
    }
}
