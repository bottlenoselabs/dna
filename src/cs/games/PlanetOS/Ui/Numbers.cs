// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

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

    public static Numbers Write(
        MemoryAllocatorLinearCpu memory,
        World world,
        in StepClock clock,
        Vector3 lookingAt)
    {
        ref readonly var climate = ref world.Get<Climate>();
        ref readonly var totals = ref world.Get<Totals>();
        ref readonly var grazers = ref world.Get<GrazerTotals>();
        ref readonly var hunters = ref world.Get<HunterTotals>();
        var text = memory.CreateStringBounded(TextCapacity);
        _ = text.AppendFormat("Year {0}   Day {1}   "u8, Calendar.GetYear(climate.StepCount), Calendar.GetDayOfYear(climate.StepCount));
        _ = text.Append(Calendar.GetSeason(climate.StepCount));
        _ = text.Append("\n"u8);

        var hour = Calendar.GetHour(lookingAt, climate.GetSunDirection(clock.StepFraction));
        var minutes = (int)(hour * MinutesPerHour) % MinutesPerDay;
        _ = text.AppendFormat("{0:00}:{1:00} where you look\n\n"u8, minutes / MinutesPerHour, minutes % MinutesPerHour);
        _ = text.AppendFormat("Average   {0:F1} °C\n"u8, totals.Temperature);
        _ = text.AppendFormat("Ice       {0:F0}%\n"u8, totals.Ice * 100);
        _ = text.AppendFormat("Rain      {0:F1} mm/day\n"u8, totals.Rain);
        _ = text.AppendFormat("Clouds    {0:F0}%\n"u8, totals.Clouds * 100);
        _ = text.AppendFormat("Plants    {0:F0}% of land\n"u8, totals.FractionOfLandWithPlants * 100);
        _ = text.AppendFormat("Grazers   {0}, {1} hungry\n"u8, grazers.Count, grazers.HungryCount);
        if (grazers.HerdCount > 0)
        {
            _ = text.AppendFormat("Herds     {0}, largest {1}\n"u8, grazers.HerdCount, grazers.LargestHerdCount);
        }

        if (hunters.HaveArrived)
        {
            _ = text.AppendFormat("Hunters   {0}\n"u8, hunters.Count);
        }
        _ = text.AppendFormat("Blankets  {0:F2} layers\n"u8, totals.WholeLayers);
        _ = text.AppendFormat("Air       {0:F1} hPa\n"u8, Air.GetPressure(Air.AllTheAir) / 100);
        _ = text.AppendFormat("CO₂       {0:F1}%\n"u8, Air.GetFraction(totals.CarbonInAir) * 100);
        _ = text.AppendFormat("O₂        {0:F1}%"u8, Air.GetFractionOfOxygen(totals.CarbonInAir) * 100);
        return new Numbers(text);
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
        GameUi.TextPanel(GameUi.GetSafeArea(gameArea).Position / pixelsPerScreenPixel, _text);
    }
}
