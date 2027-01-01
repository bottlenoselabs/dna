// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class LocalTimeTests : IDisposable
{
    public LocalTimeTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(1599, 3)]
    [InlineData(1899, 3)]
    [InlineData(1999, 30)]
    [InlineData(2099, 3)]
    [InlineData(2399, 3)]
    [InlineData(9998, 2)]
    public void GivenEveryDayOfSomeYears_WhenItsDateIsRead_ThenItIsAsInDotNet(int firstYear, int yearCount)
    {
        var day = new DateTime(firstYear, 1, 1, 23, 59, 58);
        while (day.Year < firstYear + yearCount)
        {
            var time = new LocalTime(day.Ticks);
            var made = new LocalTime(day.Year, day.Month, day.Day, 23, 59, 58);

            Assert.Equal(day.Ticks, made.Ticks);
            Assert.Equal((day.Year, day.Month, day.Day), (time.Year, time.Month, time.Day));
            Assert.Equal((23, 59, 58), (time.Hour, time.Minute, time.Second));

            if (day.Year == 9999 && day is { Month: 12, Day: 31 })
            {
                break;
            }

            day = new DateTime(day.Ticks + TimeSpan.TicksPerDay);
        }
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(2026, 0, 1)]
    [InlineData(2026, 13, 1)]
    [InlineData(2026, 1, 0)]
    [InlineData(2026, 4, 31)]
    [InlineData(2026, 2, 29)]
    [InlineData(2100, 2, 29)]
    public void GivenADayThatIsNotInTheCalendar_WhenATimeIsMade_ThenACheckFails(
        int year,
        int month,
        int day)
    {
        var time = new LocalTime(year, month, day, 0, 0, 0);

        Assert.Equal(default, time);
        Assert.Contains("isn't in the calendar", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenTheTimeIsRead_ThenItIsTheOneOfTheComputersClock()
    {
        var clockResolution = TimeSpan.FromMilliseconds(20);
        var before = new LocalTime(DateTime.Now.Ticks - clockResolution.Ticks);

        var now = LocalTime.Now;

        var after = new LocalTime(DateTime.Now.Ticks + clockResolution.Ticks);
        Assert.InRange(now.Ticks, before.Ticks, after.Ticks);
    }

    [Fact]
    public void WhenTheTimeIsReadAgainAndAgain_ThenItChangesMoreOftenThanEveryMillisecond()
    {
        var start = LocalTime.Now;
        var next = start;
        while (next == start)
        {
            next = LocalTime.Now;
        }

        var isBetweenMilliseconds = false;
        for (var read = 0; read < 1000; read++)
        {
            isBetweenMilliseconds |= LocalTime.Now.Ticks % TimeSpan.TicksPerMillisecond != 0;
        }

        Assert.True(next > start);
        Assert.True(isBetweenMilliseconds);
    }

    [Fact]
    public void GivenTwoTimes_WhenTheyAreCompared_ThenTheEarlierOneIsLess()
    {
        var earlier = new LocalTime(2026, 12, 31, 23, 59, 59, 500);

        var later = earlier + TimeSpan.FromSeconds(1);

        Assert.Equal(new LocalTime(2027, 1, 1, 0, 0, 0, 500), later);
        Assert.Equal(TimeSpan.FromSeconds(1), later - earlier);
        Assert.True(earlier < later && earlier <= later && later > earlier && later >= earlier && earlier != later);
        Assert.True(earlier.CompareTo(later) < 0 && later.CompareTo(earlier) > 0);
    }

    [Fact]
    public void GivenTheSameTimeTwice_WhenTheyAreCompared_ThenNeitherIsLess()
    {
        var time = new LocalTime(2026, 12, 31, 23, 59, 59, 500);

        var same = new LocalTime(new DateTime(2026, 12, 31, 23, 59, 59, 500).Ticks);

        Assert.True(time == same && time <= same && time >= same);
        Assert.False(time != same || time < same || time > same);
        Assert.Equal(0, time.CompareTo(same));
    }
}
