// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct WindStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.5);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ref readonly var air = ref table.GetSingleton<Air>();
        var latitudeOfRisingAir = air.LatitudeOfRisingAir;
        ReadOnlySpan<float> temperaturesOfBands = air.TemperaturesOfBands;
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<WindPlace> places = table.GetSpan<WindPlace>();
        ReadOnlySpan<Neighbors> neighbors = table.GetSpan<Neighbors>();
        ReadOnlySpan<SeaLevelTemperatureOfDay> temperaturesOfDay = table.GetSpan<SeaLevelTemperatureOfDay>();
        var motions = table.GetSpan<AirMotion>();
        for (var cell = start; cell < end; cell++)
        {
            var center = ground[cell].Center;
            ref readonly var place = ref places[cell];
            var cellNeighbors = neighbors[cell];
            var leftToRight = GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, places, cellNeighbors.Right) - GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, places, cellNeighbors.Left);
            var belowToAbove = GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, places, cellNeighbors.Above) - GetWarmerThanItsLatitude(temperaturesOfDay, temperaturesOfBands, places, cellNeighbors.Below);
            var towardWarmth = GetDegreesPerMetreTowardWarmth(center, place, leftToRight, belowToAbove);
            var fromHeat = Wind.GetWindFromHeat(center, towardWarmth, ground[cell].Height > 0);
            var circulation = Wind.GetCirculation(place, latitudeOfRisingAir, out var rainStartsAt);
            var wind = Wind.GetNoFasterThanFastest(circulation + fromHeat);
            var cellsPerStep = Wind.GetCellsPerStep(wind);
            ref var motion = ref motions[cell];
            motion.WindVelocity = wind;
            motion.FlowsOut = new Vector4(
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardLeft), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardRight), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardBelow), 0),
                Math.Max(Vector3.Dot(cellsPerStep, place.TowardAbove), 0));
            motion.RainStartsAt = rainStartsAt;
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
        ReadOnlySpan<SeaLevelTemperatureOfDay> temperaturesOfDay,
        ReadOnlySpan<float> temperaturesOfBands,
        ReadOnlySpan<WindPlace> places,
        int cell)
    {
        return temperaturesOfDay[cell].Value - temperaturesOfBands[places[cell].Band];
    }
}
