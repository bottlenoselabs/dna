// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetCalendar
{
    public const int HoursPerDay = 24;

    private const int DaysPerSeason = PlanetClimate.DaysPerYear / 4;

    public static int GetYear(long stepCount)
    {
        return (int)(stepCount / PlanetClimate.StepsPerYear) + 1;
    }

    public static int GetDayOfYear(long stepCount)
    {
        return GetDaysIntoYear(stepCount) + 1;
    }

    public static ReadOnlySpan<byte> GetSeason(long stepCount)
    {
        return (GetDaysIntoYear(stepCount) / DaysPerSeason) switch
        {
            0 => "Spring"u8,
            1 => "Summer"u8,
            2 => "Autumn"u8,
            _ => "Winter"u8
        };
    }

    public static float GetHour(Vector3 place, Vector3 sunDirection)
    {
        var placeAngle = Maths.Atan2(place.Z, place.X);
        var sunAngle = Maths.Atan2(sunDirection.Z, sunDirection.X);
        var hoursAfterNoon = (sunAngle - placeAngle) / MathF.Tau * HoursPerDay;
        var hour = (HoursPerDay / 2) + hoursAfterNoon;
        return hour - (MathF.Floor(hour / HoursPerDay) * HoursPerDay);
    }

    private static int GetDaysIntoYear(long stepCount)
    {
        return (int)(stepCount % PlanetClimate.StepsPerYear / PlanetClimate.StepsPerDay);
    }
}
