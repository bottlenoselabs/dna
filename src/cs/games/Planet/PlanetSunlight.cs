// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetSunlight
{
    private const float WattsFacingTheSun = 1361;
    private const float TiltOfThePlanet = 23.4f * MathF.PI / 180;
    private const float SmallestAtNoon = 1e-6f;

    public static void Fill(
        Span<float> watts,
        ReadOnlySpan<float> latitudes,
        float fractionOfYear)
    {
        var latitudeUnderSun = TiltOfThePlanet * MathF.Sin(fractionOfYear * MathF.Tau);
        for (var cell = 0; cell < watts.Length; cell++)
        {
            watts[cell] = GetAverageOfDay(latitudes[cell], latitudeUnderSun);
        }
    }

    public static float GetAverageOfDay(float latitude, float latitudeUnderSun)
    {
        var (sine, cosine) = MathF.SinCos(latitude);
        var (sineUnderSun, cosineUnderSun) = MathF.SinCos(latitudeUnderSun);
        var always = sine * sineUnderSun;
        var atNoon = Math.Max(cosine * cosineUnderSun, SmallestAtNoon);
        var halfDay = MathF.Acos(Math.Clamp(-always / atNoon, -1, 1));
        return WattsFacingTheSun / MathF.PI * ((halfDay * always) + (atNoon * MathF.Sin(halfDay)));
    }
}
