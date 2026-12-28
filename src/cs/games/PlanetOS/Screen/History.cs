// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[NotState]
public struct History
{
    public const int DayCount = 2 * Climate.DaysPerYear;

    public QueueBoundedInline<float, HistoryDays> Temperatures;
    public QueueBoundedInline<float, HistoryDays> PercentsOfIce;
    public QueueBoundedInline<float, HistoryDays> PercentsOfClouds;
    public QueueBoundedInline<float, HistoryDays> PercentsOfLandWithPlants;
    public QueueBoundedInline<float, HistoryDays> Grazers;
    public QueueBoundedInline<float, HistoryDays> Hunters;
    public QueueBoundedInline<float, HistoryDays> PercentsOfCarbonDioxide;
    public QueueBoundedInline<float, HistoryDays> PercentsOfOxygen;

    internal void Record(World world)
    {
        if (world.Get<Climate>().StepCount % Climate.StepsPerDay == 0)
        {
            ref readonly var totals = ref world.Get<Totals>();
            Add(
                totals.Temperature,
                totals.Ice * 100,
                totals.Clouds * 100,
                totals.FractionOfLandWithPlants * 100,
                world.Get<GrazerTotals>().Count,
                world.Get<HunterTotals>().Count,
                Air.GetFraction(totals.CarbonInAir) * 100,
                Air.GetFractionOfOxygen(totals.CarbonInAir) * 100);
        }
    }

    internal void Add(
        float temperature,
        float percentOfIce,
        float percentOfClouds,
        float percentOfLandWithPlants,
        float grazers,
        float hunters,
        float percentOfCarbonDioxide,
        float percentOfOxygen)
    {
        if (Temperatures.IsFull)
        {
            _ = Temperatures.Dequeue();
            _ = PercentsOfIce.Dequeue();
            _ = PercentsOfClouds.Dequeue();
            _ = PercentsOfLandWithPlants.Dequeue();
            _ = Grazers.Dequeue();
            _ = Hunters.Dequeue();
            _ = PercentsOfCarbonDioxide.Dequeue();
            _ = PercentsOfOxygen.Dequeue();
        }

        _ = Temperatures.Enqueue(temperature);
        _ = PercentsOfIce.Enqueue(percentOfIce);
        _ = PercentsOfClouds.Enqueue(percentOfClouds);
        _ = PercentsOfLandWithPlants.Enqueue(percentOfLandWithPlants);
        _ = Grazers.Enqueue(grazers);
        _ = Hunters.Enqueue(hunters);
        _ = PercentsOfCarbonDioxide.Enqueue(percentOfCarbonDioxide);
        _ = PercentsOfOxygen.Enqueue(percentOfOxygen);
    }
}
