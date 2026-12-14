// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetTimeTests
{
    [Fact]
    public void AYearTakesAMinute()
    {
        var clock = PlanetTime.CreateClock();

        Assert.Equal(PlanetClimate.StepsPerYear, clock.StepsPerSecond * 60);
    }

    [Fact]
    public void SpacePausesAndContinues()
    {
        var clock = PlanetTime.CreateClock();

        Press(ref clock, Key.Space);
        Assert.True(clock.IsPaused);

        Press(ref clock, Key.Space);
        Assert.False(clock.IsPaused);
    }

    [Fact]
    public void NumbersSetTheSpeed()
    {
        var clock = PlanetTime.CreateClock();

        Press(ref clock, Key.Digit3);
        Assert.Equal(16, clock.Speed);

        Press(ref clock, Key.Digit2);
        Assert.Equal(4, clock.Speed);

        Press(ref clock, Key.Digit1);
        Assert.Equal(1, clock.Speed);
    }

    private static void Press(ref GameClock clock, Key key)
    {
        var keyDown = new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
        var keyUp = new InputEvent
        {
            Type = InputEventType.KeyUp,
            Key = key
        };
        PlanetTime.Handle(ref clock, keyDown);
        PlanetTime.Handle(ref clock, keyUp);
    }
}
