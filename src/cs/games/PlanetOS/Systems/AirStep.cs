// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct AirStep : IJobBatch
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(40);

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<Neighbors> Neighbors { get; init; }

    public ArrayFixed<AirFlow> Flows { get; init; }

    public ArrayFixed<float> RainStartsAt { get; init; }

    public ArrayFixed<float> PlantCover { get; init; }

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
        ReadOnlySpan<Neighbors> neighbors = Neighbors.AsSpan();
        ReadOnlySpan<AirFlow> flows = Flows.AsSpan();
        ReadOnlySpan<float> rainStartsAt = RainStartsAt.AsSpan();
        ReadOnlySpan<float> plants = PlantCover.AsSpan();
        ReadOnlySpan<float> moisture = Moisture.AsSpan();
        var nextMoisture = NextMoisture.AsSpan();
        var wetness = Wetness.AsSpan();
        var nextClouds = NextClouds.AsSpan();
        var cloudsOfDay = CloudsOfDay.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var height = heights[cell];
            var isSea = height == 0;
            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell], height);
            var capacity = Air.GetCapacity(temperature);
            var moistureOfCell = moisture[cell];
            var dryness = Math.Max(1 - (moistureOfCell / capacity), 0);
            var ice = Climate.GetIce(seaLevelTemperatures[cell], height);
            var evaporationPerDay = isSea ? Air.SeaEvaporationPerDay * (1 - ice) : Air.PlantEvaporationPerDay * plants[cell];
            var evaporation = evaporationPerDay * dryness * Climate.DaysPerStep;

            var cellNeighbors = neighbors[cell];
            var movedByWind = Air.GetMoistureMovedByWind(moisture, flows[cell], cellNeighbors, moistureOfCell);
            var aroundTheCell = moisture[cellNeighbors.Left] + moisture[cellNeighbors.Right] + moisture[cellNeighbors.Below] + moisture[cellNeighbors.Above];
            var spread = (aroundTheCell - (4 * moistureOfCell)) * Air.SpreadPerStep;

            var next = moistureOfCell + evaporation + movedByWind + spread;
            var rainStarts = rainStartsAt[cell] * capacity;
            var rain = Math.Max(next - rainStarts, 0) * Air.FractionOfExcessRainedPerStep;
            var moistureLeft = next - rain;
            nextMoisture[cell] = moistureLeft;
            var clouds = Clouds.GetCover(moistureLeft, capacity);
            nextClouds[cell] = clouds;
            cloudsOfDay[cell] += (clouds - cloudsOfDay[cell]) / Climate.StepsPerDay;

            var rainPerDay = rain / Climate.DaysPerStep;
            wetness[cell] += (rainPerDay - wetness[cell]) * Air.WetnessChangePerStep;
        }
    }
}
