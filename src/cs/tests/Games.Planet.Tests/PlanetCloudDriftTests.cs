// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetCloudDriftTests
{
    private static readonly TimeSpan Frame = TimeSpan.FromSeconds(1 / 60.0);

    [Fact]
    public void CloudsDriftForAsLongAsThePlanetsTimePasses()
    {
        var clock = PlanetTime.CreateClock();
        var drift = new PlanetCloudDrift();

        Update(ref drift, ref clock, 0, 60 * PlanetTime.SecondsPerDay);

        Assert.InRange(drift.Days, 0.99f, 1.01f);
    }

    [Fact]
    public void CloudsDontDriftWhileTheClockIsPaused()
    {
        var clock = PlanetTime.CreateClock();
        clock.IsPaused = true;
        var drift = new PlanetCloudDrift();

        Update(ref drift, ref clock, 0, 60);

        Assert.Equal(0, drift.Days);
    }

    [Fact]
    public void CloudsDontDriftWhileDaysAreShownAsTheirAverage()
    {
        var clock = PlanetTime.CreateClock();
        clock.Speed = 240;
        var drift = new PlanetCloudDrift();

        Update(ref drift, ref clock, 1, 60);

        Assert.Equal(0, drift.Days);
    }

    [Fact]
    public void TheDriftStartsWhereItIsWithoutAJump()
    {
        var clock = PlanetTime.CreateClock();
        Update(ref clock, 600);
        var drift = new PlanetCloudDrift(0.25f);

        Update(ref drift, ref clock, 0, 1);

        Assert.InRange(drift.Days, 0.25f, 0.26f);
    }

    private static void Update(
        ref PlanetCloudDrift drift,
        ref GameClock clock,
        float fractionOfAverageDaylight,
        int frameCount)
    {
        for (var frame = 0; frame < frameCount; frame++)
        {
            Update(ref clock, 1);
            drift.Update(clock, fractionOfAverageDaylight);
        }
    }

    private static void Update(ref GameClock clock, int frameCount)
    {
        for (var frame = 0; frame < frameCount; frame++)
        {
            clock.Advance(Frame);
            while (clock.TryStep())
            {
            }
        }
    }
}
