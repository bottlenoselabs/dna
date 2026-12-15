// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetSun
{
    public const float WattsFacingTheSun = 1361;
    public const float TiltOfThePlanet = 23.4f * MathF.PI / 180;

    public static Vector3 GetDirection(float days)
    {
        var fractionOfYear = days / PlanetClimate.DaysPerYear;
        var fractionOfDay = days - MathF.Floor(days);
        var latitudeUnderSun = TiltOfThePlanet * MathF.Sin(fractionOfYear * MathF.Tau);
        var (sineOfLatitude, cosineOfLatitude) = MathF.SinCos(latitudeUnderSun);
        var (sineOfTurn, cosineOfTurn) = MathF.SinCos(fractionOfDay * MathF.Tau);
        return new Vector3(cosineOfLatitude * cosineOfTurn, sineOfLatitude, cosineOfLatitude * sineOfTurn);
    }

    public static float GetWatts(Vector3 surface, Vector3 sunDirection)
    {
        return WattsFacingTheSun * Math.Max(Vector3.Dot(surface, sunDirection), 0);
    }
}
