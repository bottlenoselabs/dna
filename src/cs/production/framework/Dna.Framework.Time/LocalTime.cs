// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
[AllowCopy]
public readonly partial struct LocalTime : IEquatable<LocalTime>, IComparable<LocalTime>
{
    private const int MonthsPerYear = 12;
    private const int DaysPerYear = 365;
    private const int DaysPer4Years = (4 * DaysPerYear) + 1;
    private const int DaysPer100Years = (25 * DaysPer4Years) - 1;
    private const int DaysPer400Years = (4 * DaysPer100Years) + 1;

    public LocalTime(long ticks)
    {
        Ticks = ticks;
    }

    public LocalTime(
        int year,
        int month,
        int day,
        int hour,
        int minute,
        int second,
        int millisecond = 0)
    {
        if (year < 1 || month is < 1 or > MonthsPerYear || day < 1 || day > GetDayCount(year, month))
        {
            Checks.Fail("A LocalTime was made with a day that isn't in the calendar."u8);
            return;
        }

        var days = CountDaysBefore(year) + day - 1;
        for (var earlierMonth = 1; earlierMonth < month; earlierMonth++)
        {
            days += GetDayCount(year, earlierMonth);
        }

        Ticks = (days * TimeSpan.TicksPerDay)
            + (hour * TimeSpan.TicksPerHour)
            + (minute * TimeSpan.TicksPerMinute)
            + (second * TimeSpan.TicksPerSecond)
            + (millisecond * TimeSpan.TicksPerMillisecond);
    }

    public long Ticks { get; }

    public int Year
    {
        get
        {
            ReadDate(out var year, out _, out _);
            return year;
        }
    }

    public int Month
    {
        get
        {
            ReadDate(out _, out var month, out _);
            return month;
        }
    }

    public int Day
    {
        get
        {
            ReadDate(out _, out _, out var day);
            return day;
        }
    }

    public int Hour => (int)(Ticks / TimeSpan.TicksPerHour % 24);

    public int Minute => (int)(Ticks / TimeSpan.TicksPerMinute % 60);

    public int Second => (int)(Ticks / TimeSpan.TicksPerSecond % 60);

    public static LocalTime operator +(LocalTime left, TimeSpan right)
    {
        return left.Add(right);
    }

    public static TimeSpan operator -(LocalTime left, LocalTime right)
    {
        return left.Subtract(right);
    }

    public static bool operator ==(LocalTime left, LocalTime right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(LocalTime left, LocalTime right)
    {
        return !left.Equals(right);
    }

    public static bool operator <(LocalTime left, LocalTime right)
    {
        return left.Ticks < right.Ticks;
    }

    public static bool operator >(LocalTime left, LocalTime right)
    {
        return left.Ticks > right.Ticks;
    }

    public static bool operator <=(LocalTime left, LocalTime right)
    {
        return left.Ticks <= right.Ticks;
    }

    public static bool operator >=(LocalTime left, LocalTime right)
    {
        return left.Ticks >= right.Ticks;
    }

    public LocalTime Add(TimeSpan duration)
    {
        return new LocalTime(Ticks + duration.Ticks);
    }

    public TimeSpan Subtract(LocalTime earlier)
    {
        return new TimeSpan(Ticks - earlier.Ticks);
    }

    public int CompareTo(LocalTime other)
    {
        return Ticks.CompareTo(other.Ticks);
    }

    public bool Equals(LocalTime other)
    {
        return Ticks == other.Ticks;
    }

    public override bool Equals(object? obj)
    {
        return obj is LocalTime other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (int)Ticks ^ (int)(Ticks >> 32);
    }

    private static bool IsLeapYear(int year)
    {
        return year % 4 == 0 && (year % 100 != 0 || year % 400 == 0);
    }

    private static int GetDayCount(int year, int month)
    {
        return month switch
        {
            2 => IsLeapYear(year) ? 29 : 28,
            4 or 6 or 9 or 11 => 30,
            _ => 31
        };
    }

    private static long CountDaysBefore(int year)
    {
        var yearCount = year - 1L;
        var leapDayCount = (yearCount / 4) - (yearCount / 100) + (yearCount / 400);
        return (yearCount * DaysPerYear) + leapDayCount;
    }

    private void ReadDate(
        out int year,
        out int month,
        out int day)
    {
        var days = (int)(Ticks / TimeSpan.TicksPerDay);
        var yearsBy400 = days / DaysPer400Years;
        days %= DaysPer400Years;
        var yearsBy100 = Math.Min(days / DaysPer100Years, 3);
        days -= yearsBy100 * DaysPer100Years;
        var yearsBy4 = days / DaysPer4Years;
        days %= DaysPer4Years;
        var years = Math.Min(days / DaysPerYear, 3);
        days -= years * DaysPerYear;

        year = (yearsBy400 * 400) + (yearsBy100 * 100) + (yearsBy4 * 4) + years + 1;
        month = 1;
        while (days >= GetDayCount(year, month))
        {
            days -= GetDayCount(year, month);
            month++;
        }

        day = days + 1;
    }
}
