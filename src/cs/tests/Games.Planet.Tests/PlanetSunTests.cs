// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetSunTests
{
    private const int StepsPerDay = PlanetClimate.StepsPerDay;
    private const float DayOfSpring = 0;
    private const float DayOfNorthernSummer = PlanetClimate.DaysPerYear / 4f;

    [Fact]
    public void TheNightSideGetsNoSunlight()
    {
        for (var step = 0; step < StepsPerDay; step++)
        {
            var sunDirection = PlanetSun.GetDirection(DayOfNorthernSummer + ((float)step / StepsPerDay));

            Assert.Equal(0, PlanetSun.GetWatts(-sunDirection, sunDirection));
            Assert.Equal(PlanetSun.WattsFacingTheSun, PlanetSun.GetWatts(sunDirection, sunDirection), 0.5f);
        }
    }

    [Fact]
    public void TheEquatorGetsAFractionOfPiOfTheSunlightInADayOfSpring()
    {
        var average = GetAverageOfDay(DayOfSpring, Vector3.UnitX);

        Assert.Equal(PlanetSun.WattsFacingTheSun / MathF.PI, average, 2f);
    }

    [Fact]
    public void ThePolesHaveDaysWithoutNightAndNightsWithoutDay()
    {
        var northInSummer = GetAverageOfDay(DayOfNorthernSummer, Vector3.UnitY);
        var southInWinter = GetAverageOfDay(DayOfNorthernSummer, -Vector3.UnitY);

        Assert.Equal(PlanetSun.WattsFacingTheSun * MathF.Sin(PlanetSun.TiltOfThePlanet), northInSummer, 2f);
        Assert.Equal(0, southInWinter);
    }

    private static float GetAverageOfDay(float day, Vector3 surface)
    {
        var sum = 0f;
        for (var step = 0; step < StepsPerDay; step++)
        {
            sum += PlanetSun.GetWatts(surface, PlanetSun.GetDirection(day + ((step + 0.5f) / StepsPerDay)));
        }

        return sum / StepsPerDay;
    }
}
