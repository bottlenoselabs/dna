// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetHistoryTests : IDisposable
{
    private readonly PlanetHistory _history;

    public PlanetHistoryTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        Assert.False(Entities.Initialize().IsError);
        _history = PlanetHistory.Create();
    }

    public void Dispose()
    {
        _history.Destroy();
        Entities.Shutdown();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void TheHistoryKeepsOneDayAfterAnother()
    {
        _history.Add(10, 5, 40, 20, 100, 12, 1);
        _history.Add(11, 6, 41, 21, 101, 11, 2);

        Assert.Equal(2, _history.Temperatures.Count);
        Assert.Equal(10, _history.Temperatures[0]);
        Assert.Equal(11, _history.Temperatures[1]);
        Assert.Equal(5, _history.PercentsOfIce[0]);
        Assert.Equal(6, _history.PercentsOfIce[1]);
        Assert.Equal(40, _history.PercentsOfClouds[0]);
        Assert.Equal(41, _history.PercentsOfClouds[1]);
        Assert.Equal(20, _history.PercentsOfLandWithPlants[0]);
        Assert.Equal(21, _history.PercentsOfLandWithPlants[1]);
        Assert.Equal(100, _history.Grazers[0]);
        Assert.Equal(101, _history.Grazers[1]);
        Assert.Equal(12, _history.PercentsOfCarbonDioxide[0]);
        Assert.Equal(11, _history.PercentsOfCarbonDioxide[1]);
        Assert.Equal(1, _history.PercentsOfOxygen[0]);
        Assert.Equal(2, _history.PercentsOfOxygen[1]);
    }

    [Fact]
    public void TheHistoryKeepsTheLastTwoYears()
    {
        const int extraDays = 3;
        for (var day = 0; day < PlanetHistory.DayCount + extraDays; day++)
        {
            _history.Add(day, 0, 0, 0, 0, 0, 0);
        }

        Assert.Equal(PlanetHistory.DayCount, _history.Temperatures.Count);
        Assert.Equal(extraDays, _history.Temperatures.PeekFront());
        Assert.Equal(PlanetHistory.DayCount + extraDays - 1, _history.Temperatures.PeekBack());
    }

    [Fact]
    public void ThePlanetIsRecordedOnceADay()
    {
        var planet = Planet.Create(1);
        _history.Record(planet);
        for (var step = 0; step < 2 * PlanetClimate.StepsPerDay; step++)
        {
            planet.Step();
            _history.Record(planet);
        }

        Assert.Equal(3, _history.Temperatures.Count);
        Assert.Equal(planet.AverageTemperature, _history.Temperatures.PeekBack());
        Assert.Equal(planet.FractionOfIce * 100, _history.PercentsOfIce.PeekBack());
        Assert.Equal(planet.FractionOfClouds * 100, _history.PercentsOfClouds.PeekBack());
        Assert.Equal(planet.FractionOfLandWithPlants * 100, _history.PercentsOfLandWithPlants.PeekBack());
        Assert.Equal(planet.FractionOfCarbonDioxide * 100, _history.PercentsOfCarbonDioxide.PeekBack());
        Assert.Equal(planet.FractionOfOxygen * 100, _history.PercentsOfOxygen.PeekBack());
        planet.Destroy();
    }

    [Fact]
    public void RecordingMakesNoGarbage()
    {
        for (var day = 0; day < PlanetHistory.DayCount; day++)
        {
            _history.Add(day, 0, 0, 0, 0, 0, 0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var day = 0; day < 100; day++)
        {
            _history.Add(day, 0, 0, 0, 0, 0, 0);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
