// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct History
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

    public static History Create()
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

    public void Record(in Planet planet)
    {
        if (planet.StepCount % Climate.StepsPerDay == 0)
        {
            Add(
                planet.AverageTemperature,
                planet.FractionOfIce * 100,
                planet.FractionOfClouds * 100,
                planet.FractionOfLandWithPlants * 100,
                planet.GrazerCount,
                planet.HunterCount,
                planet.FractionOfCarbonDioxide * 100,
                planet.FractionOfOxygen * 100);
        }
    }

    public void Add(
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

    public void Destroy()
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
