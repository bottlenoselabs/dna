// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetClimateCellsStep : IJobBatch
{
    public Vector3 SunDirection { get; init; }

    public float FractionLetThroughByCarbonDioxide { get; init; }

    public ArrayFixed<float> Moisture { get; init; }

    public ArrayFixed<PlanetLayerTemperatures> LayerTemperatures { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> Plants { get; init; }

    public ArrayFixed<float> Temperatures { get; init; }

    public ArrayFixed<Vector3> Centers { get; init; }

    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<float> NextTemperatures { get; init; }

    public ArrayFixed<float> Ice { get; init; }

    public ArrayFixed<float> IceOfDay { get; init; }

    public ArrayFixed<float> Clouds { get; init; }

    public ArrayFixed<float> TemperaturesOfDay { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var sunDirection = SunDirection;
        var fractionLetThroughByCarbonDioxide = FractionLetThroughByCarbonDioxide;
        ReadOnlySpan<float> moisture = Moisture.AsSpan();
        var layerTemperatures = LayerTemperatures.AsSpan();
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> plants = Plants.AsSpan();
        ReadOnlySpan<float> temperatures = Temperatures.AsSpan();
        ReadOnlySpan<Vector3> centers = Centers.AsSpan();
        ReadOnlySpan<PlanetNeighbors> neighbors = Neighbors.AsSpan();
        var nextTemperatures = NextTemperatures.AsSpan();
        var ice = Ice.AsSpan();
        var iceOfDay = IceOfDay.AsSpan();
        ReadOnlySpan<float> clouds = Clouds.AsSpan();
        var temperaturesOfDay = TemperaturesOfDay.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var temperature = temperatures[cell];
            var height = heights[cell];
            var isSea = height == 0;
            var cloudsOfCell = clouds[cell];
            var fractionReflectedByGround = isSea ? PlanetClimate.FractionReflectedBySea : float.Lerp(PlanetClimate.FractionReflectedByLand, PlanetClimate.FractionReflectedByPlants, plants[cell]);
            var fractionReflectedBelowClouds = float.Lerp(fractionReflectedByGround, PlanetClimate.FractionReflectedByIce, ice[cell]);
            var fractionReflected = float.Lerp(fractionReflectedBelowClouds, PlanetClouds.FractionReflected, cloudsOfCell);
            var watts = PlanetSun.GetWatts(centers[cell], sunDirection) * (1 - fractionReflected);
            var fractionAbsorbed = PlanetLayers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell], cloudsOfCell);
            watts += PlanetLayers.Exchange(ref layerTemperatures[cell], temperature, fractionAbsorbed);
            watts += PlanetClimate.GetWattsFromNeighbors(temperatures, neighbors[cell], temperature);
            var next = temperature + (watts * (isSea ? PlanetClimate.DegreesPerWattOfSea : PlanetClimate.DegreesPerWattOfLand));
            nextTemperatures[cell] = next;
            ice[cell] = PlanetClimate.GetIce(next, height);
            iceOfDay[cell] += (ice[cell] - iceOfDay[cell]) / PlanetClimate.StepsPerDay;
            temperaturesOfDay[cell] += (next - temperaturesOfDay[cell]) / PlanetClimate.StepsPerDay;
        }
    }
}
