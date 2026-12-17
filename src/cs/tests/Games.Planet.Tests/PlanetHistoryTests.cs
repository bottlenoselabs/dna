// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetHistoryTests : IDisposable
{
    private PlanetHistory _history;

    public PlanetHistoryTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _history = PlanetHistory.Create();
    }

    public void Dispose()
    {
        _history.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void TheHistoryKeepsOneDayAfterAnother()
    {
        _history.Add(10, 5);
        _history.Add(11, 6);

        Assert.Equal([10f, 11f], _history.Temperatures.ToArray());
        Assert.Equal([5f, 6f], _history.PercentsOfIce.ToArray());
        Assert.Equal(0, _history.Oldest);
    }

    [Fact]
    public void TheHistoryKeepsTheLastTwoYears()
    {
        const int extraDays = 3;
        for (var day = 0; day < PlanetHistory.DayCount + extraDays; day++)
        {
            _history.Add(day, 0);
        }

        Assert.Equal(PlanetHistory.DayCount, _history.Temperatures.Length);
        Assert.Equal(extraDays, _history.Oldest);
        Assert.Equal(extraDays, _history.Temperatures[_history.Oldest]);
        Assert.Equal(PlanetHistory.DayCount + extraDays - 1, _history.Temperatures[_history.Oldest - 1]);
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

        Assert.Equal(3, _history.Temperatures.Length);
        Assert.Equal(planet.AverageTemperature, _history.Temperatures[^1]);
        Assert.Equal(planet.FractionOfIce * 100, _history.PercentsOfIce[^1]);
        planet.Destroy();
    }

    [Fact]
    public void RecordingMakesNoGarbage()
    {
        for (var day = 0; day < PlanetHistory.DayCount; day++)
        {
            _history.Add(day, 0);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var day = 0; day < 100; day++)
        {
            _history.Add(day, 0);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }
}
