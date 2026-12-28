// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

[NotState]
public readonly struct History
{
    public const int DayCount = 2 * Climate.DaysPerYear;

    public DequeFixed<float> Temperatures { get; private init; }

    public DequeFixed<float> PercentsOfIce { get; private init; }

    public DequeFixed<float> PercentsOfClouds { get; private init; }

    public DequeFixed<float> PercentsOfLandWithPlants { get; private init; }

    public DequeFixed<float> Grazers { get; private init; }

    public DequeFixed<float> Hunters { get; private init; }

    public DequeFixed<float> PercentsOfCarbonDioxide { get; private init; }

    public DequeFixed<float> PercentsOfOxygen { get; private init; }

    internal static History Create()
    {
        return new History
        {
            Temperatures = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfIce = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfClouds = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfLandWithPlants = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            Grazers = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            Hunters = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfCarbonDioxide = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfOxygen = DequeFixed.Create<float>(Memory.Allocator, DayCount)
        };
    }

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
            _ = Temperatures.PopFront();
            _ = PercentsOfIce.PopFront();
            _ = PercentsOfClouds.PopFront();
            _ = PercentsOfLandWithPlants.PopFront();
            _ = Grazers.PopFront();
            _ = Hunters.PopFront();
            _ = PercentsOfCarbonDioxide.PopFront();
            _ = PercentsOfOxygen.PopFront();
        }

        _ = Temperatures.PushBack(temperature);
        _ = PercentsOfIce.PushBack(percentOfIce);
        _ = PercentsOfClouds.PushBack(percentOfClouds);
        _ = PercentsOfLandWithPlants.PushBack(percentOfLandWithPlants);
        _ = Grazers.PushBack(grazers);
        _ = Hunters.PushBack(hunters);
        _ = PercentsOfCarbonDioxide.PushBack(percentOfCarbonDioxide);
        _ = PercentsOfOxygen.PushBack(percentOfOxygen);
    }

    internal void Destroy()
    {
        PercentsOfOxygen.Destroy();
        PercentsOfCarbonDioxide.Destroy();
        Hunters.Destroy();
        Grazers.Destroy();
        PercentsOfLandWithPlants.Destroy();
        PercentsOfClouds.Destroy();
        PercentsOfIce.Destroy();
        Temperatures.Destroy();
    }
}
