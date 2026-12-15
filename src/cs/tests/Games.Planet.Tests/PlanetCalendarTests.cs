// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetCalendarTests
{
    private const int StepsPerDay = PlanetClimate.StepsPerDay;

    [Theory]
    [InlineData(0, 1, 1, "SPRING")]
    [InlineData(StepsPerDay - 1, 1, 1, "SPRING")]
    [InlineData(StepsPerDay * 90, 1, 91, "SUMMER")]
    [InlineData(StepsPerDay * 200, 1, 201, "AUTUMN")]
    [InlineData(StepsPerDay * 359, 1, 360, "WINTER")]
    [InlineData(StepsPerDay * 360, 2, 1, "SPRING")]
    public void StepsMakeYearsDaysAndSeasons(
        long stepCount,
        int year,
        int day,
        string season)
    {
        Assert.Equal(year, PlanetCalendar.GetYear(stepCount));
        Assert.Equal(day, PlanetCalendar.GetDayOfYear(stepCount));
        Assert.Equal(season, System.Text.Encoding.UTF8.GetString(PlanetCalendar.GetSeason(stepCount)));
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(0.25f, 18)]
    [InlineData(0.5f, 0)]
    [InlineData(0.75f, 6)]
    public void ItIsNoonUnderTheSunAndLaterBehindIt(float fractionOfDay, float hour)
    {
        var sunAtNoon = PlanetSun.GetDirection(0);
        var sunLater = PlanetSun.GetDirection(fractionOfDay);

        Assert.Equal(hour, PlanetCalendar.GetHour(sunAtNoon, sunLater), 0.01f);
    }

    [Fact]
    public void ItIsMorningWhereTheSunRises()
    {
        var sunDirection = PlanetSun.GetDirection(0.3f);
        var aLittleLater = PlanetSun.GetDirection(0.31f);
        var place = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, sunDirection));
        var placeAtSunrise = Vector3.Dot(place, aLittleLater) > 0 ? place : -place;

        Assert.Equal(6, PlanetCalendar.GetHour(placeAtSunrise, sunDirection), 0.01f);
    }
}
