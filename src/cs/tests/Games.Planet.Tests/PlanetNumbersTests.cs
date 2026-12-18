// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetNumbersTests : IDisposable
{
    private readonly Planet _planet;
    private readonly PlanetNumbers _numbers;

    public PlanetNumbersTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _planet = Planet.Create(1);
        _numbers = PlanetNumbers.Create();
    }

    public void Dispose()
    {
        _numbers.Destroy();
        _planet.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void TheNumbersSayWhenItIsAndHowThePlanetIs()
    {
        var clock = PlanetTime.CreateClock();

        _numbers.Write(
            _planet,
            clock,
            _planet.GetSunDirection(0));

        var rows = ReadRows();
        Assert.Equal(12, rows.Length);
        Assert.Equal("YEAR 1   DAY 1   SPRING", rows[0]);
        Assert.Equal("12:00 WHERE YOU LOOK", rows[1]);
        Assert.Equal("SPEED 1X", rows[2]);
        Assert.Equal(string.Empty, rows[3]);
        Assert.Matches(@"^AVERAGE   1\d\.\d°C$", rows[4]);
        Assert.Matches(@"^ICE       \d+%$", rows[5]);
        Assert.Matches(@"^RAIN      \d\.\d MM A DAY$", rows[6]);
        Assert.Equal("PLANTS    0% OF LAND", rows[7]);
        Assert.Matches(@"^BLANKETS  0\.\d\d LAYERS$", rows[8]);
        Assert.Equal("AIR       5.1 HPA", rows[9]);
        Assert.Equal("CO2       11.8%", rows[10]);
        Assert.Equal("OXYGEN    1.0%", rows[11]);
    }

    [Fact]
    public void WritingTheNumbersMakesNoGarbage()
    {
        var clock = PlanetTime.CreateClock();
        var lookingAt = _planet.GetSunDirection(0);
        WriteAgain(clock, lookingAt);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 100; frame++)
        {
            WriteAgain(clock, lookingAt);
        }

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void APausedClockSaysSo()
    {
        var clock = PlanetTime.CreateClock();
        clock.IsPaused = true;

        _numbers.Write(
            _planet,
            clock,
            _planet.GetSunDirection(0));

        Assert.Equal("PAUSED", ReadRows()[2]);
    }

    private string[] ReadRows()
    {
        return System.Text.Encoding.UTF8.GetString(_numbers.Text).Split('\n');
    }

    private void WriteAgain(in GameClock clock, Vector3 lookingAt)
    {
        _numbers.Write(
            _planet,
            clock,
            lookingAt);
    }
}
