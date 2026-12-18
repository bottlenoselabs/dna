// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetNumbers
{
    private const int TextCapacity = 320;
    private const int FontPixelsPerScreen = 360;
    private static readonly Vector2 PlotSize = new(100, 24);
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = PlanetCalendar.HoursPerDay * MinutesPerHour;

    private readonly StringFixed _text;

    private PlanetNumbers(StringFixed text)
    {
        _text = text;
    }

    public ReadOnlySpan<byte> Text => _text.AsUtf8();

    public static PlanetNumbers Create()
    {
        return new PlanetNumbers(StringFixed.Create(Memory.Allocator, TextCapacity));
    }

    public void Write(
        in Planet planet,
        in GameClock clock,
        Vector3 lookingAt)
    {
        _text.Clear();
        _ = _text.AppendFormat("YEAR {0}   DAY {1}   "u8, PlanetCalendar.GetYear(planet.StepCount), PlanetCalendar.GetDayOfYear(planet.StepCount));
        _ = _text.Append(PlanetCalendar.GetSeason(planet.StepCount));
        _ = _text.Append("\n"u8);

        var hour = PlanetCalendar.GetHour(lookingAt, planet.GetSunDirection(clock.StepFraction));
        var minutes = (int)(hour * MinutesPerHour) % MinutesPerDay;
        _ = _text.AppendFormat("{0:00}:{1:00} WHERE YOU LOOK\n"u8, minutes / MinutesPerHour, minutes % MinutesPerHour);
        _ = clock.IsPaused ? _text.Append("PAUSED"u8) : _text.AppendFormat("SPEED {0}X"u8, clock.Speed);
        _ = _text.Append("\n\n"u8);
        _ = _text.AppendFormat("AVERAGE   {0:F1}°C\n"u8, planet.AverageTemperature);
        _ = _text.AppendFormat("ICE       {0:F0}%\n"u8, planet.FractionOfIce * 100);
        _ = _text.AppendFormat("RAIN      {0:F1} MM A DAY\n"u8, planet.AverageRainPerDay);
        _ = _text.AppendFormat("PLANTS    {0:F0}% OF LAND\n"u8, planet.FractionOfLandWithPlants * 100);
        _ = _text.AppendFormat("BLANKETS  {0:F2} LAYERS\n"u8, planet.WholeLayers);
        _ = _text.AppendFormat("AIR       {0:F1} HPA\n"u8, planet.AirPressure / 100);
        _ = _text.AppendFormat("CO2       {0:F1}%\n"u8, planet.FractionOfCarbonDioxide * 100);
        _ = _text.AppendFormat("OXYGEN    {0:F1}%"u8, planet.FractionOfOxygen * 100);
    }

    public static void BeginUi(GpuTexture renderTarget)
    {
        var scale = Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
        Ui.BeginFrame(renderTarget.Width, renderTarget.Height, scale);
    }

    public void Show(in PlanetHistory history, ref bool isTemperatureShown)
    {
        if (!Ui.BeginWindow("Planet"u8, default))
        {
            return;
        }

        Ui.Text(Text);
        Ui.Text("LAST 2 YEARS"u8);
        var plotOptions = new UiPlotOptions
        {
            Size = PlotSize
        };
        Ui.PlotLines(
            "AVERAGE °C"u8,
            history.Temperatures,
            plotOptions);
        Ui.PlotLines(
            "ICE %"u8,
            history.PercentsOfIce,
            plotOptions);
        Ui.PlotLines(
            "PLANTS %"u8,
            history.PercentsOfLandWithPlants,
            plotOptions);
        Ui.PlotLines(
            "CO2 %"u8,
            history.PercentsOfCarbonDioxide,
            plotOptions);
        Ui.PlotLines(
            "OXYGEN %"u8,
            history.PercentsOfOxygen,
            plotOptions);
        _ = Ui.Checkbox("TEMPERATURE (T)"u8, ref isTemperatureShown);
        if (isTemperatureShown)
        {
            Ui.Text("BLUE -30°C  WHITE 0°C  RED 30°C"u8);
        }

        Ui.EndWindow();
    }

    public void Destroy()
    {
        _text.Destroy();
    }
}
