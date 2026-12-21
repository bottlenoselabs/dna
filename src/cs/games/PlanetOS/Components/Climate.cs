// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Climate
{
    public const int DaysPerYear = 360;
    public const int StepsPerDay = 40;
    public const int StepsPerYear = DaysPerYear * StepsPerDay;

    public const float DaysPerStep = 1f / StepsPerDay;

    private const float SecondsPerYear = 31_557_600;
    internal const float SecondsPerStep = SecondsPerYear / StepsPerYear;

    private const float JoulesPerDegreeOfSea = 6e7f;
    private const float JoulesPerDegreeOfLand = 1.2e7f;
    internal const float DegreesPerWattOfSea = SecondsPerStep / JoulesPerDegreeOfSea;
    internal const float DegreesPerWattOfLand = SecondsPerStep / JoulesPerDegreeOfLand;

    private const float SpreadOfHeat = 0.55f;
    private const float WattsPerDegreeBetweenCells = SpreadOfHeat / (Grid.RadiansPerCell * Grid.RadiansPerCell);


    internal const float FractionReflectedBySea = 0.06f;
    internal const float FractionReflectedByLand = 0.3f;
    internal const float FractionReflectedByPlants = 0.15f;
    internal const float FractionReflectedByIce = 0.6f;
    private const float SeaStartsToFreeze = 0;
    private const float SnowStartsToStay = 2;
    private const float AllIsFrozen = -6;

    private const float DegreesLostAtHighestLand = 15;
    private const float FirstTemperatureAtEquator = 30.5f;
    private const float FirstDegreesLostAtPoles = 35;

    private int _stepOfYear;
    private float _fractionLetThroughByCarbonDioxide;

    public long StepCount { get; private set; }

    public readonly float FractionLetThroughByCarbonDioxide => _fractionLetThroughByCarbonDioxide;

    public readonly int StepsLeftInDay => StepsPerDay - (_stepOfYear % StepsPerDay);

    public readonly Vector3 SunDirectionOfStep => GetSunDirection(0.5f);

    public readonly bool IsEvenStep => StepCount % 2 == 0;

    public static Climate Create()
    {
        var climate = default(Climate);
        climate.SetCarbonDioxide(Air.FirstCarbonDioxide);
        return climate;
    }

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return Sun.GetDirection((_stepOfYear + fractionOfStep) / StepsPerDay);
    }

    public void SetCarbonDioxide(float carbonDioxide)
    {
        _fractionLetThroughByCarbonDioxide = Layers.GetFractionLetThroughByCarbonDioxide(carbonDioxide);
    }

    public void EndStep()
    {
        _stepOfYear = (_stepOfYear + 1) % StepsPerYear;
        StepCount++;
    }

    internal static float GetWattsFromNeighbors(
        ReadOnlySpan<SeaLevelTemperature> temperatures,
        Neighbors neighbors,
        float temperature,
        bool isEvenStep)
    {
        var sum = temperatures[neighbors.Left].Get(isEvenStep) + temperatures[neighbors.Right].Get(isEvenStep) + temperatures[neighbors.Below].Get(isEvenStep) + temperatures[neighbors.Above].Get(isEvenStep);
        return (sum - (4 * temperature)) * WattsPerDegreeBetweenCells;
    }

    internal static float GetFirstSeaLevelTemperature(Vector3 center)
    {
        var sineOfLatitude = center.Y;
        return FirstTemperatureAtEquator - (FirstDegreesLostAtPoles * sineOfLatitude * sineOfLatitude);
    }

    internal static float GetTemperature(
        float seaLevelTemperature,
        float height)
    {
        return seaLevelTemperature - (height * DegreesLostAtHighestLand);
    }

    internal static float GetIce(float seaLevelTemperature, float height)
    {
        var temperature = GetTemperature(seaLevelTemperature, height);
        var firstIce = height == 0 ? SeaStartsToFreeze : SnowStartsToStay;
        return Math.Clamp((firstIce - temperature) / (firstIce - AllIsFrozen), 0, 1);
    }

    internal static LayerTemperatures GetFirstLayerTemperatures(
        float seaLevelTemperature,
        float height,
        float moisture)
    {
        var clouds = Clouds.GetCover(moisture, seaLevelTemperature, height);
        var fractionLetThrough = Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide);
        var fractionAbsorbed = Layers.GetFractionAbsorbed(fractionLetThrough, moisture, clouds);
        return Layers.GetBalanced(seaLevelTemperature, fractionAbsorbed);
    }
}
