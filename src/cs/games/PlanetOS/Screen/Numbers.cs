// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Numbers
{
    private const int TextCapacity = 384;
    private const int FontPixelsPerScreen = 720;
    private const float HistoryWindowWidth = 202;
    private const float HistoryWindowMargin = 16;
    private static readonly Vector2 EditorPosition = new(288, 16);
    private static readonly Vector2 PlotSize = new(100, 24);
    private const float VersionMargin = 16;
    private static readonly Vector4 VersionColor = new(0x9A / 255f, 0xA1 / 255f, 0xAC / 255f, 1);
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = Calendar.HoursPerDay * MinutesPerHour;

    private readonly StringFixed _text;

    private Numbers(StringFixed text)
    {
        _text = text;
    }

    public ReadOnlySpan<byte> Text => _text.AsUtf8();

    public static Numbers Create()
    {
        return new Numbers(StringFixed.Create(Memory.Allocator, TextCapacity));
    }

    public void Write(
        World world,
        in GameClock clock,
        Vector3 lookingAt)
    {
        ref readonly var climate = ref world.Get<Climate>();
        ref readonly var totals = ref world.Get<Totals>();
        ref readonly var grazers = ref world.Get<GrazerTotals>();
        ref readonly var hunters = ref world.Get<HunterTotals>();
        _text.Clear();
        _ = _text.AppendFormat("Year {0}   Day {1}   "u8, Calendar.GetYear(climate.StepCount), Calendar.GetDayOfYear(climate.StepCount));
        _ = _text.Append(Calendar.GetSeason(climate.StepCount));
        _ = _text.Append("\n"u8);

        var hour = Calendar.GetHour(lookingAt, climate.GetSunDirection(clock.StepFraction));
        var minutes = (int)(hour * MinutesPerHour) % MinutesPerDay;
        _ = _text.AppendFormat("{0:00}:{1:00} where you look\n\n"u8, minutes / MinutesPerHour, minutes % MinutesPerHour);
        _ = _text.AppendFormat("Average   {0:F1} °C\n"u8, totals.Temperature);
        _ = _text.AppendFormat("Ice       {0:F0}%\n"u8, totals.Ice * 100);
        _ = _text.AppendFormat("Rain      {0:F1} mm/day\n"u8, totals.Rain);
        _ = _text.AppendFormat("Clouds    {0:F0}%\n"u8, totals.Clouds * 100);
        _ = _text.AppendFormat("Plants    {0:F0}% of land\n"u8, totals.FractionOfLandWithPlants * 100);
        _ = _text.AppendFormat("Grazers   {0}, {1} hungry\n"u8, grazers.Count, grazers.HungryCount);
        if (grazers.HerdCount > 0)
        {
            _ = _text.AppendFormat("Herds     {0}, largest {1}\n"u8, grazers.HerdCount, grazers.LargestHerdCount);
        }

        if (hunters.HaveArrived)
        {
            _ = _text.AppendFormat("Hunters   {0}\n"u8, hunters.Count);
        }
        _ = _text.AppendFormat("Blankets  {0:F2} layers\n"u8, totals.WholeLayers);
        _ = _text.AppendFormat("Air       {0:F1} hPa\n"u8, Air.GetPressure(Air.AllTheAir) / 100);
        _ = _text.AppendFormat("CO₂       {0:F1}%\n"u8, Air.GetFraction(totals.CarbonInAir) * 100);
        _ = _text.AppendFormat("O₂        {0:F1}%"u8, Air.GetFractionOfOxygen(totals.CarbonInAir) * 100);
    }

    public static float BeginUi(GpuTexture renderTarget, TimeSpan elapsedTime)
    {
        var scale = Math.Max(1, (int)MathF.Round((float)renderTarget.Height / FontPixelsPerScreen));
        Ui.BeginFrame(
            renderTarget.Width,
            renderTarget.Height,
            scale,
            elapsedTime);
        return (float)renderTarget.Width / scale;
    }

    public void Show(
        in History history,
        float screenWidth,
        ref View view)
    {
        if (Ui.BeginWindow("Planet"u8, default))
        {
            Ui.Text(Text, UiTextStyle.Value);
            _ = Ui.Checkbox("Temperature (T)"u8, ref view.IsTemperatureShown);
            if (view.IsTemperatureShown)
            {
                Ui.Text("Blue -30 °C  white 0 °C  red 30 °C"u8);
            }

            _ = Ui.Checkbox("Clouds (C)"u8, ref view.AreCloudsShown);
            _ = Ui.Checkbox("Wind (W)"u8, ref view.IsWindShown);
            if (view.IsWindShown)
            {
                Ui.Text("Each arrow: a day of wind"u8);
            }

            _ = Ui.Checkbox("Grazers (G)"u8, ref view.AreGrazersShown);
            if (view.AreGrazersShown)
            {
                Ui.Text("Each dot: a herd of grazers"u8);
                Ui.Text("Red: hungry today"u8);
                Ui.Text("Large and dark: a pack of hunters"u8);
            }
            Ui.EndWindow();
        }

        var historyOptions = new UiWindowOptions
        {
            Position = new Vector2(screenWidth - HistoryWindowWidth - HistoryWindowMargin, HistoryWindowMargin)
        };
        if (Ui.BeginWindow("Last 2 years"u8, historyOptions))
        {
            ShowHistory(history);
            Ui.EndWindow();
        }
    }

    public static void ShowVersion()
    {
        var name = "planetOS "u8;
        var nameSize = Ui.MeasureText(name);
        var versionSize = Ui.MeasureText(GameBuild.Version);
        var labelSize = new Vector2(nameSize.X + versionSize.X, versionSize.Y);
        var labelTopLeft = Ui.Size - labelSize - new Vector2(VersionMargin, VersionMargin);
        Ui.AddText(labelTopLeft, name, VersionColor);
        Ui.AddText(labelTopLeft + new Vector2(nameSize.X, 0), GameBuild.Version, VersionColor);
    }

    public static void ShowEditor(Plugin editor, ref GameClock clock)
    {
        var editorOptions = new UiWindowOptions
        {
            Position = EditorPosition
        };
        if (editor.BeginWindow(ref clock, editorOptions))
        {
            editor.EndWindow();
        }
    }

    private static void ShowHistory(in History history)
    {
        var plotOptions = new UiPlotOptions
        {
            Size = PlotSize
        };
        Ui.PlotLines(
            "Average °C"u8,
            history.Temperatures,
            plotOptions);
        Ui.PlotLines(
            "Ice %"u8,
            history.PercentsOfIce,
            plotOptions);
        Ui.PlotLines(
            "Clouds %"u8,
            history.PercentsOfClouds,
            plotOptions);
        Ui.PlotLines(
            "Plants %"u8,
            history.PercentsOfLandWithPlants,
            plotOptions);
        Ui.PlotLines(
            "Grazers"u8,
            history.Grazers,
            plotOptions);
        Ui.PlotLines(
            "Hunters"u8,
            history.Hunters,
            plotOptions);
        Ui.PlotLines(
            "CO₂ %"u8,
            history.PercentsOfCarbonDioxide,
            plotOptions);
        Ui.PlotLines(
            "O₂ %"u8,
            history.PercentsOfOxygen,
            plotOptions);
    }

    public void Destroy()
    {
        _text.Destroy();
    }
}
