// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetAirStep : IJobBatch
{
    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<PlanetAirFlow> Flows { get; init; }

    public ArrayFixed<float> RainStartsAt { get; init; }

    public ArrayFixed<float> Plants { get; init; }

    public ArrayFixed<float> Moisture { get; init; }

    public ArrayFixed<float> NextMoisture { get; init; }

    public ArrayFixed<float> Wetness { get; init; }

    public ArrayFixed<float> NextClouds { get; init; }

    public ArrayFixed<float> CloudsOfDay { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<PlanetNeighbors> neighbors = Neighbors.AsSpan();
        ReadOnlySpan<PlanetAirFlow> flows = Flows.AsSpan();
        ReadOnlySpan<float> rainStartsAt = RainStartsAt.AsSpan();
        ReadOnlySpan<float> plants = Plants.AsSpan();
        ReadOnlySpan<float> moisture = Moisture.AsSpan();
        var nextMoisture = NextMoisture.AsSpan();
        var wetness = Wetness.AsSpan();
        var nextClouds = NextClouds.AsSpan();
        var cloudsOfDay = CloudsOfDay.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var height = heights[cell];
            var isSea = height == 0;
            var temperature = PlanetClimate.GetTemperature(seaLevelTemperatures[cell], height);
            var capacity = PlanetAir.GetCapacity(temperature);
            var moistureOfCell = moisture[cell];
            var dryness = Math.Max(1 - (moistureOfCell / capacity), 0);
            var ice = PlanetClimate.GetIce(seaLevelTemperatures[cell], height);
            var evaporationPerDay = isSea ? PlanetAir.SeaEvaporationPerDay * (1 - ice) : PlanetAir.PlantEvaporationPerDay * plants[cell];
            var evaporation = evaporationPerDay * dryness * PlanetClimate.DaysPerStep;

            var cellNeighbors = neighbors[cell];
            var movedByWind = PlanetAir.GetMoistureMovedByWind(moisture, flows[cell], cellNeighbors, moistureOfCell);
            var aroundTheCell = moisture[cellNeighbors.Left] + moisture[cellNeighbors.Right] + moisture[cellNeighbors.Below] + moisture[cellNeighbors.Above];
            var spread = (aroundTheCell - (4 * moistureOfCell)) * PlanetAir.SpreadPerStep;

            var next = moistureOfCell + evaporation + movedByWind + spread;
            var rainStarts = rainStartsAt[cell] * capacity;
            var rain = Math.Max(next - rainStarts, 0) * PlanetAir.FractionOfExcessRainedPerStep;
            var moistureLeft = next - rain;
            nextMoisture[cell] = moistureLeft;
            var clouds = PlanetClouds.GetCover(moistureLeft, capacity);
            nextClouds[cell] = clouds;
            cloudsOfDay[cell] += (clouds - cloudsOfDay[cell]) / PlanetClimate.StepsPerDay;

            var rainPerDay = rain / PlanetClimate.DaysPerStep;
            wetness[cell] += (rainPerDay - wetness[cell]) * PlanetAir.WetnessChangePerStep;
        }
    }
}
