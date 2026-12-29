// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Numbers
{
    private const int TextCapacity = 384;
    private const int FontPixelsPerScreen = 720;
    private const float PauseKeyTop = 0.955f;
    private const int MinutesPerHour = 60;
    private const int MinutesPerDay = Calendar.HoursPerDay * MinutesPerHour;

    private readonly StringBounded _text;

    private Numbers(StringBounded text)
    {
        _text = text;
    }

    [UnscopedRef]
    public ReadOnlySpan<byte> Text => _text.AsUtf8();

    public static Numbers Create()
    {
        return new Numbers(StringBounded.Create(Memory.Allocator, TextCapacity));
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

    public static void ShowPauseKey(in GpuViewport gameArea, float pixelsPerScreenPixel)
    {
        var safeArea = GameUi.GetSafeArea(gameArea);
        var center = safeArea.Position + (safeArea.Size * new Vector2(0.5f, PauseKeyTop));
        GameUi.KeyPrompt(center / pixelsPerScreenPixel, "Esc"u8, "Pause"u8);
    }

    public void Show(in GpuViewport gameArea, float pixelsPerScreenPixel)
    {
        GameUi.TextPanel(GameUi.GetSafeArea(gameArea).Position / pixelsPerScreenPixel, Text);
    }

    public void Destroy()
    {
        _text.Destroy();
    }
}
