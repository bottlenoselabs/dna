// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetNumbers
{
    private const int LineCapacity = 64;
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = PlanetCalendar.HoursPerDay * MinutesPerHour;

    private readonly StringFixed _line;

    private PlanetNumbers(StringFixed line)
    {
        _line = line;
    }

    public static PlanetNumbers Create()
    {
        return new PlanetNumbers(StringFixed.Create(Memory.Allocator, LineCapacity));
    }

    public void Write(
        in PlanetText text,
        in Planet planet,
        in GameClock clock,
        Vector3 lookingAt)
    {
        _line.Clear();
        _ = _line.AppendFormat("YEAR {0}   DAY {1}   "u8, PlanetCalendar.GetYear(planet.StepCount), PlanetCalendar.GetDayOfYear(planet.StepCount));
        _ = _line.Append(PlanetCalendar.GetSeason(planet.StepCount));
        text.Write(0, 0, _line.AsUtf8());

        var hour = PlanetCalendar.GetHour(lookingAt, planet.GetSunDirection(clock.StepFraction));
        var minutes = (int)(hour * MinutesPerHour) % MinutesPerDay;
        _line.Clear();
        _ = _line.AppendFormat("{0:00}:{1:00} WHERE YOU LOOK"u8, minutes / MinutesPerHour, minutes % MinutesPerHour);
        text.Write(0, 1, _line.AsUtf8());

        _line.Clear();
        _ = clock.IsPaused ? _line.Append("PAUSED"u8) : _line.AppendFormat("SPEED {0}X"u8, clock.Speed);
        text.Write(0, 2, _line.AsUtf8());

        _line.Clear();
        _ = _line.AppendFormat("AVERAGE   {0:F1}°C"u8, planet.AverageTemperature);
        text.Write(0, 4, _line.AsUtf8());

        _line.Clear();
        _ = _line.AppendFormat("ICE       {0:F0}%"u8, planet.FractionOfIce * 100);
        text.Write(0, 5, _line.AsUtf8());
    }

    public void Destroy()
    {
        _line.Destroy();
    }
}
