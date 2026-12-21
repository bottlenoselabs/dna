// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Air
{
    public const float SeaEvaporationPerDay = 15;
    public const float PlantEvaporationPerDay = 5;
    public const float SpreadPerStep = 0.02f;
    public const float FractionOfExcessRainedPerStep = 0.1f;
    public const float WetnessChangePerStep = Climate.DaysPerStep / DaysOfWetness;
    public const long EarthsAirAsCarbon = 2_130_000_000_000_000;
    public const float PressureOfEarthsAir = 101_325;
    public const float FractionOfEarthsAir = 0.005f;
    public const long AllTheAir = (long)(EarthsAirAsCarbon * (double)FractionOfEarthsAir);
    public const float FirstCarbonDioxide = 60;
    public const long FirstCarbon = (long)(FirstCarbonDioxide / (double)PressureOfEarthsAir * EarthsAirAsCarbon);
    public const long FirstOxygen = AllTheAir / 100;

    internal const int LatitudeBandCount = 90;

    private const float DaysOfWetness = 30;
    private const float MoistureAtFifteenDegrees = 25;
    private const float MoistureGrowthPerDegree = 0.065f;
    private const float LeastMoisture = 0.5f;
    private const float FirstFractionOfCapacity = 0.75f;

    private readonly ArrayFixed<float> _cellsInBands;
    private readonly ArrayFixed<float> _temperaturesOfBands;

    public Air(in Cells cells)
    {
        _cellsInBands = ArrayFixed.Create<float>(Memory.Allocator, LatitudeBandCount);
        _temperaturesOfBands = ArrayFixed.Create<float>(Memory.Allocator, LatitudeBandCount);
        for (var band = 0; band < LatitudeBandCount; band++)
        {
            _ = _cellsInBands.Add(0);
            _ = _temperaturesOfBands.Add(0);
        }

        foreach (ref readonly var place in cells.Table.GetSpan<WindPlace>())
        {
            _cellsInBands[place.Band] += 1;
        }
    }

    public float LatitudeOfRisingAir { get; private set; }

    public readonly ReadOnlySpan<float> TemperaturesOfBands => _temperaturesOfBands.AsSpan();

    public void Measure(
        in Cells cells,
        Vector3 sunDirection)
    {
        var temperaturesOfBands = _temperaturesOfBands.AsSpan();
        temperaturesOfBands.Clear();
        ReadOnlySpan<WindPlace> places = cells.Table.GetSpan<WindPlace>();
        ReadOnlySpan<SeaLevelTemperatureOfDay> temperaturesOfDay = cells.Table.GetSpan<SeaLevelTemperatureOfDay>();
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            temperaturesOfBands[places[cell].Band] += temperaturesOfDay[cell].Value;
        }

        for (var band = 0; band < LatitudeBandCount; band++)
        {
            temperaturesOfBands[band] /= Math.Max(_cellsInBands[band], 1);
        }

        LatitudeOfRisingAir = Wind.GetLatitudeOfRisingAir(sunDirection);
    }

    public readonly void Destroy()
    {
        _cellsInBands.Destroy();
        _temperaturesOfBands.Destroy();
    }

    internal static float GetFirstMoisture(float temperature)
    {
        return FirstFractionOfCapacity * GetCapacity(temperature);
    }

    internal static float GetPressure(long amount)
    {
        return (float)(amount * (double)PressureOfEarthsAir / EarthsAirAsCarbon);
    }

    internal static float GetFraction(long amount)
    {
        return (float)((double)amount / AllTheAir);
    }

    internal static float GetFractionOfOxygen(long carbonInAir)
    {
        var oxygen = FirstOxygen + (FirstCarbon - carbonInAir);
        return GetFraction(oxygen);
    }

    internal static float GetCapacity(float temperature)
    {
        var capacity = MoistureAtFifteenDegrees * Maths.Exp(MoistureGrowthPerDegree * (temperature - 15));
        return Math.Max(capacity, LeastMoisture);
    }

    internal static float GetMoistureMovedByWind(
        ReadOnlySpan<Moisture> moisture,
        in AirFlow flow,
        in Neighbors neighbors,
        float moistureOfCell,
        bool isEvenStep)
    {
        var comingIn = (flow.InFromLeft * moisture[neighbors.Left].Get(isEvenStep)) + (flow.InFromRight * moisture[neighbors.Right].Get(isEvenStep)) + (flow.InFromBelow * moisture[neighbors.Below].Get(isEvenStep)) + (flow.InFromAbove * moisture[neighbors.Above].Get(isEvenStep));
        return comingIn - (flow.Out * moistureOfCell);
    }
}
