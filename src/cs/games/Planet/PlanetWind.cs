// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetWind
{
    public const float MetresPerRadian = 6_371_000;
    public const float SecondsPerDay = PlanetClimate.SecondsPerStep * PlanetClimate.StepsPerDay;
    public const float FastestWind = 15;

    private const float SpinPerSecond = MathF.Tau / SecondsPerDay;
    private const float CirculationSpeed = 5.7f;
    private const float ShareOfCirculationTowardRisingAir = 0.4f;
    private const float BandsPerRadian = 3;
    private const float ShareOfSunsLatitudeFollowed = 0.4f;
    private const float Gravity = 9.81f;
    private const float HeightOfWarmedAir = 1000;
    private const float AverageKelvin = 288;
    private const float FrictionOverSea = 1e-5f;
    private const float FrictionOverLand = 4e-5f;
    private const float RainStartsOnAverage = 0.8f;
    private const float RainStartsSoonerOrLater = 0.15f;

    public static float GetLatitudeOfRisingAir(Vector3 sunDirection)
    {
        return ShareOfSunsLatitudeFollowed * Maths.Asin(Math.Clamp(sunDirection.Y, -1, 1));
    }

    public static float GetLatitudeFromRisingAir(in PlanetWindPlace place, float latitudeOfRisingAir)
    {
        return place.Latitude - (latitudeOfRisingAir * place.CosineOfLatitude);
    }

    public static Vector3 GetCirculation(
        in PlanetWindPlace place,
        float latitudeOfRisingAir,
        out float rainStartsAt)
    {
        var fromRisingAir = GetLatitudeFromRisingAir(place, latitudeOfRisingAir);
        var (sine, cosine) = Maths.SinCos(BandsPerRadian * fromRisingAir);
        var sineOfTwice = 2 * sine * cosine;
        var cosineOfTwice = (2 * cosine * cosine) - 1;
        rainStartsAt = RainStartsOnAverage - (RainStartsSoonerOrLater * cosineOfTwice);
        var eastward = -cosine;
        var northward = -ShareOfCirculationTowardRisingAir * sineOfTwice;
        return ((place.East * eastward) + (place.North * northward)) * CirculationSpeed;
    }

    public static Vector3 GetWindFromHeat(
        Vector3 center,
        Vector3 degreesPerMetreTowardWarmth,
        bool isLand)
    {
        var push = degreesPerMetreTowardWarmth * (Gravity * HeightOfWarmedAir / AverageKelvin);
        var spin = 2 * SpinPerSecond * center.Y;
        var friction = isLand ? FrictionOverLand : FrictionOverSea;
        var turned = Vector3.Cross(center, push) * spin;
        return ((push * friction) - turned) / ((friction * friction) + (spin * spin));
    }

    public static Vector3 GetNoFasterThanFastest(Vector3 wind)
    {
        var speed = wind.Length();
        return speed > FastestWind ? wind * (FastestWind / speed) : wind;
    }

    public static Vector3 GetCellsPerStep(Vector3 wind)
    {
        return wind * (PlanetClimate.SecondsPerStep / (MetresPerRadian * PlanetGrid.RadiansPerCell));
    }

    public static Vector3 GetRadiansPerDay(Vector3 wind)
    {
        return wind * (SecondsPerDay / MetresPerRadian);
    }
}
