// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.


namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class CalendarTests
{
    private const int StepsPerDay = Climate.StepsPerDay;

    [Theory]
    [InlineData(0, 1, 1, "Spring")]
    [InlineData(StepsPerDay - 1, 1, 1, "Spring")]
    [InlineData(StepsPerDay * 90, 1, 91, "Summer")]
    [InlineData(StepsPerDay * 200, 1, 201, "Autumn")]
    [InlineData(StepsPerDay * 359, 1, 360, "Winter")]
    [InlineData(StepsPerDay * 360, 2, 1, "Spring")]
    public void StepsMakeYearsDaysAndSeasons(
        long stepCount,
        int year,
        int day,
        string season)
    {
        Assert.Equal(year, Calendar.GetYear(stepCount));
        Assert.Equal(day, Calendar.GetDayOfYear(stepCount));
        Assert.Equal(season, System.Text.Encoding.UTF8.GetString(Calendar.GetSeason(stepCount)));
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(0.25f, 18)]
    [InlineData(0.5f, 0)]
    [InlineData(0.75f, 6)]
    public void ItIsNoonUnderTheSunAndLaterBehindIt(float fractionOfDay, float hour)
    {
        var sunAtNoon = Sun.GetDirection(0);
        var sunLater = Sun.GetDirection(fractionOfDay);

        Assert.Equal(hour, Calendar.GetHour(sunAtNoon, sunLater), 0.01f);
    }

    [Fact]
    public void ItIsMorningWhereTheSunRises()
    {
        var sunDirection = Sun.GetDirection(0.3f);
        var aLittleLater = Sun.GetDirection(0.31f);
        var place = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, sunDirection));
        var placeAtSunrise = Vector3.Dot(place, aLittleLater) > 0 ? place : -place;

        Assert.Equal(6, Calendar.GetHour(placeAtSunrise, sunDirection), 0.01f);
    }
}
