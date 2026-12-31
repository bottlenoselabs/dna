// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct WindStep : IParallelSystem
{
    public static float BudgetShare => 0.03f;

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(in EntityBatch batch)
    {
        ref readonly var air = ref batch.GetSingleton<Air>();
        var latitudeOfRisingAir = air.LatitudeOfRisingAir;
        ReadOnlySpan<float> temperaturesOfBands = air.TemperaturesOfBands;
        var ground = batch.Read<Ground>();
        var places = batch.Read<WindPlace>();
        var neighbors = batch.Read<Neighbors>();
        var temperaturesOfDay = batch.Read<SeaLevelTemperatureOfDay>();
        var motions = batch.Write<AirMotion>();
        foreach (var cell in batch)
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
            ref var motion = ref motions.Get(cell);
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
