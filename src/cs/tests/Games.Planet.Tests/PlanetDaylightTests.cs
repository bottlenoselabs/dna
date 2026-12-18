// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetDaylightTests : IDisposable
{
    private static readonly TimeSpan Frame = TimeSpan.FromSeconds(1 / 60.0);

    private readonly Planet _planet;

    public PlanetDaylightTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Entities.Initialize().IsError);
        _planet = Planet.Create(1);
    }

    public void Dispose()
    {
        _planet.Destroy();
        Entities.Shutdown();
        Memory.Shutdown();
    }

    [Theory]
    [InlineData(Key.Digit1, 0)]
    [InlineData(Key.Digit2, 0)]
    [InlineData(Key.Digit3, 1)]
    [InlineData(Key.Digit4, 1)]
    public void FastDaysAreShownAsTheirAverage(Key speed, float fractionOfAverage)
    {
        var clock = PlanetTime.CreateClock();
        PlanetTime.Handle(ref clock, Press(speed));
        var daylight = new PlanetDaylight();

        Update(ref daylight, ref clock, 60);

        Assert.Equal(fractionOfAverage, daylight.FractionOfAverage);
    }

    [Fact]
    public void TheAverageFadesInWithoutAJump()
    {
        var clock = PlanetTime.CreateClock();
        var daylight = new PlanetDaylight();
        Update(ref daylight, ref clock, 60);
        PlanetTime.Handle(ref clock, Press(Key.Digit4));

        Update(ref daylight, ref clock, 1);

        Assert.InRange(daylight.FractionOfAverage, 0.01f, 0.2f);
    }

    [Fact]
    public void TheSunMovesSmoothlyBetweenSteps()
    {
        var clock = PlanetTime.CreateClock();
        var daylight = new PlanetDaylight();
        Update(ref daylight, ref clock, 1);
        var before = daylight.SunDirection;

        Update(ref daylight, ref clock, 1);

        Assert.True(clock.StepFraction > 0);
        Assert.NotEqual(before, daylight.SunDirection);
    }

    private void Update(
        ref PlanetDaylight daylight,
        ref GameClock clock,
        int frameCount)
    {
        for (var frame = 0; frame < frameCount; frame++)
        {
            clock.Advance(Frame);
            daylight.Update(
                _planet,
                clock,
                Frame);
        }
    }

    private static InputEvent Press(Key key)
    {
        return new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
    }
}
