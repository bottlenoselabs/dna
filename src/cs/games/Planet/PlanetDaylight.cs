// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetDaylight
{
    private const float SecondsPerDayWithNight = 1;
    private const float SecondsPerDayWithAverage = 0.5f;
    private const float SecondsToChange = 0.3f;

    public Vector3 SunDirection { get; private set; }

    public float FractionOfAverage { get; private set; }

    public void Update(
        in Planet planet,
        in GameClock clock,
        TimeSpan elapsedTime)
    {
        SunDirection = planet.GetSunDirection(clock.StepFraction);
        var stepsPerSecond = clock.StepsPerSecond * (float)clock.Speed;
        var secondsPerDay = PlanetClimate.StepsPerDay / Math.Max(stepsPerSecond, float.Epsilon);
        var wanted = Math.Clamp((SecondsPerDayWithNight - secondsPerDay) / (SecondsPerDayWithNight - SecondsPerDayWithAverage), 0, 1);
        var change = (float)elapsedTime.TotalSeconds / SecondsToChange;
        FractionOfAverage += Math.Clamp(wanted - FractionOfAverage, -change, change);
    }
}
