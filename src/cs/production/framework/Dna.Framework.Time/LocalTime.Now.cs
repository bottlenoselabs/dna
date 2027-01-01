// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct LocalTime
{
    private const int FirstCalendarYear = 1900;

    public static LocalTime Now
    {
        get
        {
            if (TargetPlatform.IsWindows)
            {
                return ReadNowOnWindows();
            }

            return TargetPlatform.IsUnix || TargetPlatform.IsBrowser ? ReadNowFromC() : default;
        }
    }

    private static LocalTime ReadNowFromC()
    {
        ClockTime clock;
        CalendarTime calendar;
        unsafe
        {
            if (Unix.ReadClock(&clock, 0) != 0 || Unix.ConvertToLocalTime(&clock.Seconds, &calendar) == 0)
            {
                return default;
            }
        }

        var time = new LocalTime(
            FirstCalendarYear + calendar.YearsSince1900,
            calendar.MonthsSinceJanuary + 1,
            calendar.Day,
            calendar.Hour,
            calendar.Minute,
            calendar.Second);
        return time + new TimeSpan(clock.Microseconds * TimeSpan.TicksPerMicrosecond);
    }
}
