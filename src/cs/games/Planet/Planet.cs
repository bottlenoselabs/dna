// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Planet
{
    private PlanetClimate _climate;

    public ArrayFixed<float> Heights { get; private init; }

    public readonly ReadOnlySpan<float> Ice => _climate.Ice;

    public readonly ReadOnlySpan<float> IceOfDay => _climate.IceOfDay;

    public static Planet Create(uint seed)
    {
        var heights = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        PlanetTerrain.Fill(heights, seed);
        return new Planet
        {
            Heights = heights,
            _climate = new PlanetClimate(heights)
        };
    }

    public readonly long StepCount => _climate.StepCount;

    public readonly float AverageTemperature => _climate.AverageTemperature;

    public readonly float FractionOfIce => _climate.FractionOfIce;

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return _climate.GetSunDirection(fractionOfStep);
    }

    public readonly float GetTemperature(int cell)
    {
        return _climate.GetTemperature(cell);
    }

    public void Step()
    {
        _climate.Step();
    }

    public int Step(int maximumCount)
    {
        return _climate.Step(maximumCount);
    }

    public void Destroy()
    {
        _climate.Destroy();
        Heights.Destroy();
    }
}
