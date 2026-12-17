// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetHistory
{
    public const int DayCount = 2 * PlanetClimate.DaysPerYear;

    public DequeFixed<float> Temperatures { get; private init; }

    public DequeFixed<float> PercentsOfIce { get; private init; }

    public DequeFixed<float> PercentsOfLandWithPlants { get; private init; }

    public DequeFixed<float> CarbonDioxide { get; private init; }

    public static PlanetHistory Create()
    {
        return new PlanetHistory
        {
            Temperatures = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfIce = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            PercentsOfLandWithPlants = DequeFixed.Create<float>(Memory.Allocator, DayCount),
            CarbonDioxide = DequeFixed.Create<float>(Memory.Allocator, DayCount)
        };
    }

    public void Record(in Planet planet)
    {
        if (planet.StepCount % PlanetClimate.StepsPerDay == 0)
        {
            Add(
                planet.AverageTemperature,
                planet.FractionOfIce * 100,
                planet.FractionOfLandWithPlants * 100,
                planet.CarbonDioxide);
        }
    }

    public void Add(
        float temperature,
        float percentOfIce,
        float percentOfLandWithPlants,
        float carbonDioxide)
    {
        if (Temperatures.IsFull)
        {
            _ = Temperatures.PopFront();
            _ = PercentsOfIce.PopFront();
            _ = PercentsOfLandWithPlants.PopFront();
            _ = CarbonDioxide.PopFront();
        }

        _ = Temperatures.PushBack(temperature);
        _ = PercentsOfIce.PushBack(percentOfIce);
        _ = PercentsOfLandWithPlants.PushBack(percentOfLandWithPlants);
        _ = CarbonDioxide.PushBack(carbonDioxide);
    }

    public void Destroy()
    {
        CarbonDioxide.Destroy();
        PercentsOfLandWithPlants.Destroy();
        PercentsOfIce.Destroy();
        Temperatures.Destroy();
    }
}
