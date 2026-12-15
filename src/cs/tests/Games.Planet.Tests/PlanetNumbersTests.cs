// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetNumbersTests : IDisposable
{
    private readonly Planet _planet;
    private readonly PlanetText _text;
    private readonly PlanetNumbers _numbers;

    public PlanetNumbersTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _planet = Planet.Create(1);
        _text = PlanetText.Create();
        _numbers = PlanetNumbers.Create();
    }

    public void Dispose()
    {
        _numbers.Destroy();
        _text.Destroy();
        _planet.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void TheNumbersSayWhenItIsAndHowThePlanetIs()
    {
        var clock = PlanetTime.CreateClock();

        _numbers.Write(
            _text,
            _planet,
            clock,
            _planet.GetSunDirection(0));

        Assert.Equal("YEAR 1   DAY 1   SPRING", PlanetTextReader.ReadRow(_text, 0));
        Assert.Equal("12:00 WHERE YOU LOOK", PlanetTextReader.ReadRow(_text, 1));
        Assert.Equal("SPEED 1X", PlanetTextReader.ReadRow(_text, 2));
        Assert.Matches(@"^AVERAGE   1\d\.\d°C$", PlanetTextReader.ReadRow(_text, 4));
        Assert.Matches(@"^ICE       \d+%$", PlanetTextReader.ReadRow(_text, 5));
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
            _text,
            _planet,
            clock,
            _planet.GetSunDirection(0));

        Assert.Equal("PAUSED", PlanetTextReader.ReadRow(_text, 2));
    }

    private void WriteAgain(in GameClock clock, System.Numerics.Vector3 lookingAt)
    {
        _text.Clear();
        _numbers.Write(
            _text,
            _planet,
            clock,
            lookingAt);
    }
}
