// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetHistory
{
    public const int DayCount = 2 * PlanetClimate.DaysPerYear;

    private ArrayFixed<float> _temperatures;
    private ArrayFixed<float> _percentsOfIce;
    private int _next;

    public readonly ReadOnlySpan<float> Temperatures => _temperatures.AsSpan();

    public readonly ReadOnlySpan<float> PercentsOfIce => _percentsOfIce.AsSpan();

    public readonly int Oldest => _temperatures.Count < DayCount ? 0 : _next;

    public static PlanetHistory Create()
    {
        return new PlanetHistory
        {
            _temperatures = ArrayFixed.Create<float>(Memory.Allocator, DayCount),
            _percentsOfIce = ArrayFixed.Create<float>(Memory.Allocator, DayCount)
        };
    }

    public void Record(in Planet planet)
    {
        if (planet.StepCount % PlanetClimate.StepsPerDay == 0)
        {
            Add(planet.AverageTemperature, planet.FractionOfIce * 100);
        }
    }

    public void Add(float temperature, float percentOfIce)
    {
        if (_temperatures.Count < DayCount)
        {
            _ = _temperatures.Add(temperature);
            _ = _percentsOfIce.Add(percentOfIce);
        }
        else
        {
            _temperatures[_next] = temperature;
            _percentsOfIce[_next] = percentOfIce;
        }

        _next = (_next + 1) % DayCount;
    }

    public void Destroy()
    {
        _percentsOfIce.Destroy();
        _temperatures.Destroy();
    }
}
