// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct WindStep : IJobBatch
{
    public float LatitudeOfRisingAir { get; init; }

    public ArrayFixed<Vector3> Centers { get; init; }

    public ArrayFixed<WindPlace> Places { get; init; }

    public ArrayFixed<Neighbors> Neighbors { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<int> Bands { get; init; }

    public ArrayFixed<float> TemperaturesOfBands { get; init; }

    public ArrayFixed<float> TemperaturesOfDay { get; init; }

    public ArrayFixed<Vector3> Winds { get; init; }

    public ArrayFixed<Vector4> FlowsOut { get; init; }

    public ArrayFixed<float> RainStartsAt { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var latitudeOfRisingAir = LatitudeOfRisingAir;
        ReadOnlySpan<Vector3> centers = Centers.AsSpan();
        ReadOnlySpan<WindPlace> places = Places.AsSpan();
        ReadOnlySpan<Neighbors> neighbors = Neighbors.AsSpan();
        ReadOnlySpan<float> heights = Heights.AsSpan();
        var winds = Winds.AsSpan();
        var flowsOut = FlowsOut.AsSpan();
        var rainStartsAt = RainStartsAt.AsSpan();
        ReadOnlySpan<float> temperaturesOfDay = TemperaturesOfDay.AsSpan();
        ReadOnlySpan<float> temperaturesOfBands = TemperaturesOfBands.AsSpan();
        ReadOnlySpan<int> bands = Bands.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var center = centers[cell];
            ref readonly var place = ref places[cell];
            var cellNeighbors = neighbors[cell];
            var leftToRight = GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, bands, cellNeighbors.Right) - GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, bands, cellNeighbors.Left);
            var belowToAbove = GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, bands, cellNeighbors.Above) - GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, bands, cellNeighbors.Below);
            var towardWarmth = GetDegreesPerMetreTowardWarmth(center, place, leftToRight, belowToAbove);
            var fromHeat = Wind.GetWindFromHeat(center, towardWarmth, heights[cell] > 0);
            var circulation = Wind.GetCirculation(place, latitudeOfRisingAir, out var rainStartsAtCell);
            var wind = Wind.GetNoFasterThanFastest(circulation + fromHeat);
            winds[cell] = wind;
            var cellsPerStep = Wind.GetCellsPerStep(wind);
            flowsOut[cell] = new Vector4(
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardLeft), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardRight), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardBelow), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardAbove), 0));
            rainStartsAt[cell] = rainStartsAtCell;
        }
    }

    private static Vector3 GetDegreesPerMetreTowardWarmth(
        Vector3 center,
        in WindPlace place,
        float leftToRight,
        float belowToAbove)
    {
        var perRadian = (place.PerRadianFromLeftToRight * leftToRight) + (place.PerRadianFromBelowToAbove * belowToAbove);
        var alongTheGround = perRadian - (center * Vector3.Dot(perRadian, center));
        return alongTheGround / Wind.MetresPerRadian;
    }

    private static float GetWarmerThanItsLatitude(
        ReadOnlySpan<float> temperaturesOfDay,
        ReadOnlySpan<float> temperaturesOfBands,
        ReadOnlySpan<int> bands,
        int cell)
    {
        return temperaturesOfDay[cell] - temperaturesOfBands[bands[cell]];
    }
}
