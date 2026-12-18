// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetLayers
{
    public const int Count = 2;

    private const float JoulesPerDegreeOfEarthsAir = 1.03e7f;
    private const float JoulesPerDegreeOfAllTheAir = JoulesPerDegreeOfEarthsAir * PlanetAir.FractionOfEarthsAir;
    internal const float DegreesPerWattOfLayer = PlanetClimate.SecondsPerStep * Count / JoulesPerDegreeOfAllTheAir;

    private const float CarbonDioxideThatStartsToAbsorb = 0.015f;
    private const float CarbonDioxideStrength = 0.058f;
    private const float MoistureThatStartsToAbsorb = 14;

    private const float StefanBoltzmann = 5.670374e-8f;
    private const float KelvinAtZeroCelsius = 273.15f;

    public static float GetFractionLetThroughByCarbonDioxide(float carbonDioxide)
    {
        var pressure = Math.Max(carbonDioxide, 0);
        return Maths.Pow(1 + (pressure / CarbonDioxideThatStartsToAbsorb), -CarbonDioxideStrength);
    }

    public static float GetFractionLetThroughByWater(float moisture)
    {
        var growth = 1 + (Math.Max(moisture, 0) / MoistureThatStartsToAbsorb);
        return 1 / MathF.Sqrt(MathF.Sqrt(growth));
    }

    public static float GetFractionAbsorbed(
        float fractionLetThroughByCarbonDioxide,
        float moisture,
        float clouds)
    {
        var letThroughByClouds = 1 - (PlanetClouds.FractionOfInfraredAbsorbed * clouds);
        return 1 - (fractionLetThroughByCarbonDioxide * GetFractionLetThroughByWater(moisture) * letThroughByClouds);
    }

    public static float GetWholeLayers(float fractionAbsorbed)
    {
        return Count * fractionAbsorbed / (2 - fractionAbsorbed);
    }

    public static float GetWattsGivenOff(float temperature)
    {
        var kelvin = temperature + KelvinAtZeroCelsius;
        var squared = kelvin * kelvin;
        return StefanBoltzmann * squared * squared;
    }

    public static float GetWattsGivenOffPerDegree(float temperature)
    {
        var kelvin = temperature + KelvinAtZeroCelsius;
        return 4 * StefanBoltzmann * kelvin * kelvin * kelvin;
    }

    public static float GetTemperatureGivingOff(float watts)
    {
        return MathF.Sqrt(MathF.Sqrt(watts / StefanBoltzmann)) - KelvinAtZeroCelsius;
    }

    public static PlanetLayerTemperatures GetBalanced(
        float surfaceTemperature,
        float fractionAbsorbed)
    {
        var givenOffBySurface = GetWattsGivenOff(surfaceTemperature);
        return new PlanetLayerTemperatures
        {
            Lower = GetTemperatureGivingOff(givenOffBySurface * (1 + fractionAbsorbed) / (2 + fractionAbsorbed)),
            Upper = GetTemperatureGivingOff(givenOffBySurface / (2 + fractionAbsorbed))
        };
    }

    public static float GetWattsToSpace(
        in PlanetLayerTemperatures layers,
        float surfaceTemperature,
        float fractionAbsorbed)
    {
        var letThrough = 1 - fractionAbsorbed;
        var upIntoUpper = (letThrough * GetWattsGivenOff(surfaceTemperature)) + (fractionAbsorbed * GetWattsGivenOff(layers.Lower));
        return (letThrough * upIntoUpper) + (fractionAbsorbed * GetWattsGivenOff(layers.Upper));
    }

    public static float Exchange(
        ref PlanetLayerTemperatures layers,
        float surfaceTemperature,
        float fractionAbsorbed)
    {
        var letThrough = 1 - fractionAbsorbed;
        var givenOffBySurface = GetWattsGivenOff(surfaceTemperature);
        var givenOffByLower = fractionAbsorbed * GetWattsGivenOff(layers.Lower);
        var givenOffByUpper = fractionAbsorbed * GetWattsGivenOff(layers.Upper);
        var upIntoUpper = (letThrough * givenOffBySurface) + givenOffByLower;
        var wattsOfLower = (fractionAbsorbed * (givenOffBySurface + givenOffByUpper)) - (2 * givenOffByLower);
        var wattsOfUpper = (fractionAbsorbed * upIntoUpper) - (2 * givenOffByUpper);
        layers.Lower += GetChange(wattsOfLower, layers.Lower, fractionAbsorbed);
        layers.Upper += GetChange(wattsOfUpper, layers.Upper, fractionAbsorbed);
        var downOntoSurface = givenOffByLower + (letThrough * givenOffByUpper);
        return downOntoSurface - givenOffBySurface;
    }

    private static float GetChange(
        float watts,
        float temperature,
        float fractionAbsorbed)
    {
        var wattsLostPerDegree = 2 * fractionAbsorbed * GetWattsGivenOffPerDegree(temperature);
        return watts * DegreesPerWattOfLayer / (1 + (DegreesPerWattOfLayer * wattsLostPerDegree));
    }
}
