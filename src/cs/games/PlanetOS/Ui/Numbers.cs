// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Numbers
{
    private const int TextCapacity = 640;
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
        var safeArea = Ui.GetSafeArea(gameArea);
        var center = safeArea.Position + (safeArea.Size * new Vector2(0.5f, PauseKeyTop));
        var key = Ui.IsGamepadUsed ? "Menu"u8 : "Esc"u8;
        GameUi.KeyPrompt(center / pixelsPerScreenPixel, key, "Pause"u8);
    }

    public void AddCell(
        World world,
        in Daylight daylight,
        in Ray ray)
    {
        ref readonly var cells = ref world.Get<Cells>();
        var isFound = Surface.TryFindCell(
            ray,
            cells.Ground,
            out var cell,
            out _);
        if (!isFound)
        {
            return;
        }

        var table = cells.Table;
        var isEvenStep = world.Get<Climate>().IsEvenStep;
        var height = table.GetSpan<Ground>()[cell].Height;
        var seaLevelTemperature = Maths.Lerp(
            table.GetSpan<SeaLevelTemperature>()[cell].Get(isEvenStep),
            table.GetSpan<SeaLevelTemperatureOfDay>()[cell].Value,
            daylight.FractionOfAverage);
        var ice = Maths.Lerp(
            table.GetSpan<Ice>()[cell].Value,
            table.GetSpan<IceOfDay>()[cell].Value,
            daylight.FractionOfAverage);
        var clouds = Maths.Lerp(
            table.GetSpan<CloudCover>()[cell].Value,
            table.GetSpan<CloudsOfDay>()[cell].Value,
            daylight.FractionOfAverage);
        var isLand = height > 0;
        _ = _text.Append("\n\nWhere you point\n"u8);
        _ = _text.Append(isLand ? "Land      "u8 : "Sea       "u8);
        _ = _text.AppendFormat("{0:F1} °C\n"u8, Climate.GetTemperature(seaLevelTemperature, height));
        _ = _text.AppendFormat("Ice       {0:F0}%\n"u8, ice * 100);
        _ = _text.AppendFormat("Clouds    {0:F0}%"u8, clouds * 100);
        if (isLand)
        {
            AddLife(world, table.GetSpan<PlantCover>()[cell].Value, cell);
        }
    }

    public void Show(in GpuViewport gameArea, float pixelsPerScreenPixel)
    {
        GameUi.TextPanel(Ui.GetSafeArea(gameArea).Position / pixelsPerScreenPixel, _text);
    }

    private static int CountPlaces(EntityQuery query, int cell)
    {
        var count = 0;
        foreach (var table in query)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                count += place.Cell == cell ? 1 : 0;
            }
        }

        return count;
    }

    private void AddLife(
        World world,
        float plants,
        int cell)
    {
        _ = _text.AppendFormat("\nPlants    {0:F0}%\n"u8, plants * 100);
        _ = _text.AppendFormat("Grazers   {0}"u8, CountPlaces(world.Query<Place, Grazer>(), cell));
        if (world.Get<HunterTotals>().HaveArrived)
        {
            _ = _text.AppendFormat("\nHunters   {0}"u8, CountPlaces(world.Query<Place, Hunter>(), cell));
        }
    }
}
