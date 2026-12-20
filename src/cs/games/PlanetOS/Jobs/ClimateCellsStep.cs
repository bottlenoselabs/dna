// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct ClimateCellsStep : IJobBatch
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(25);

    public Vector3 SunDirection { get; init; }

    public float FractionLetThroughByCarbonDioxide { get; init; }

    public ArrayFixed<float> Moisture { get; init; }

    public ArrayFixed<LayerTemperatures> LayerTemperatures { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> PlantCover { get; init; }

    public ArrayFixed<float> Temperatures { get; init; }

    public ArrayFixed<Vector3> Centers { get; init; }

    public ArrayFixed<Neighbors> Neighbors { get; init; }

    public ArrayFixed<float> NextTemperatures { get; init; }

    public ArrayFixed<float> Ice { get; init; }

    public ArrayFixed<float> IceOfDay { get; init; }

    public ArrayFixed<float> CloudCover { get; init; }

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
        ReadOnlySpan<float> plants = PlantCover.AsSpan();
        ReadOnlySpan<float> temperatures = Temperatures.AsSpan();
        ReadOnlySpan<Vector3> centers = Centers.AsSpan();
        ReadOnlySpan<Neighbors> neighbors = Neighbors.AsSpan();
        var nextTemperatures = NextTemperatures.AsSpan();
        var ice = Ice.AsSpan();
        var iceOfDay = IceOfDay.AsSpan();
        ReadOnlySpan<float> clouds = CloudCover.AsSpan();
        var temperaturesOfDay = TemperaturesOfDay.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var temperature = temperatures[cell];
            var height = heights[cell];
            var isSea = height == 0;
            var cloudsOfCell = clouds[cell];
            var fractionReflectedByGround = isSea ? Climate.FractionReflectedBySea : float.Lerp(Climate.FractionReflectedByLand, Climate.FractionReflectedByPlants, plants[cell]);
            var fractionReflectedBelowClouds = float.Lerp(fractionReflectedByGround, Climate.FractionReflectedByIce, ice[cell]);
            var fractionReflected = float.Lerp(fractionReflectedBelowClouds, Clouds.FractionReflected, cloudsOfCell);
            var watts = Sun.GetWatts(centers[cell], sunDirection) * (1 - fractionReflected);
            var fractionAbsorbed = Layers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell], cloudsOfCell);
            watts += Layers.Exchange(ref layerTemperatures[cell], temperature, fractionAbsorbed);
            watts += Climate.GetWattsFromNeighbors(temperatures, neighbors[cell], temperature);
            var next = temperature + (watts * (isSea ? Climate.DegreesPerWattOfSea : Climate.DegreesPerWattOfLand));
            nextTemperatures[cell] = next;
            ice[cell] = Climate.GetIce(next, height);
            iceOfDay[cell] += (ice[cell] - iceOfDay[cell]) / Climate.StepsPerDay;
            temperaturesOfDay[cell] += (next - temperaturesOfDay[cell]) / Climate.StepsPerDay;
        }
    }
}
