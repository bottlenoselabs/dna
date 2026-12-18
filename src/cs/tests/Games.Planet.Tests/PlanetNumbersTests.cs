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
        Assert.False(Entities.Initialize().IsError);
        _planet = Planet.Create(1);
        _numbers = PlanetNumbers.Create();
    }

    public void Dispose()
    {
        _numbers.Destroy();
        _planet.Destroy();
        Entities.Shutdown();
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
        Assert.Equal(14, rows.Length);
        Assert.Equal("Year 1   Day 1   Spring", rows[0]);
        Assert.Equal("12:00 where you look", rows[1]);
        Assert.Equal("Speed 1×", rows[2]);
        Assert.Equal(string.Empty, rows[3]);
        Assert.Matches(@"^Average   1\d\.\d °C$", rows[4]);
        Assert.Matches(@"^Ice       \d+%$", rows[5]);
        Assert.Matches(@"^Rain      \d\.\d mm/day$", rows[6]);
        Assert.Matches(@"^Clouds    \d+%$", rows[7]);
        Assert.Equal("Plants    0% of land", rows[8]);
        Assert.Equal("Grazers   0, 0 hungry", rows[9]);
        Assert.Matches(@"^Blankets  0\.\d\d layers$", rows[10]);
        Assert.Equal("Air       5.1 hPa", rows[11]);
        Assert.Equal("CO₂       11.8%", rows[12]);
        Assert.Equal("O₂        1.0%", rows[13]);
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

        Assert.Equal("Paused", ReadRows()[2]);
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
