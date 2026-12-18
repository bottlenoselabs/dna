// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetCloudDrift
{
    private const float DaysBeforeStartingAgain = 64;
    private const float MostDaysPerSecond = 1;

    private double _lastSteps;
    private bool _isStarted;

    public PlanetCloudDrift(float days)
    {
        Days = days;
    }

    public float Days { get; private set; }

    public void Update(
        in GameClock clock,
        TimeSpan elapsedTime)
    {
        var steps = clock.StepCount + (double)clock.StepFraction;
        var elapsedSteps = _isStarted ? steps - _lastSteps : 0;
        _lastSteps = steps;
        _isStarted = true;
        var elapsedDays = (float)(elapsedSteps / PlanetClimate.StepsPerDay);
        var mostDays = (float)elapsedTime.TotalSeconds * MostDaysPerSecond;
        Days = (Days + Math.Min(elapsedDays, mostDays)) % DaysBeforeStartingAgain;
    }
}
