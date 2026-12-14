// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetClimate
{
    public const int StepsPerYear = DaysPerYear * StepsPerDay;

    private const int DaysPerYear = 360;
    private const int StepsPerDay = 40;
    private const float SecondsPerYear = 31_557_600;
    private const float SecondsPerStep = SecondsPerYear / StepsPerYear;

    private const float JoulesPerDegreeOfSea = 6e7f;
    private const float JoulesPerDegreeOfLand = 1.2e7f;
    private const float DegreesPerWattOfSea = SecondsPerStep / JoulesPerDegreeOfSea;
    private const float DegreesPerWattOfLand = SecondsPerStep / JoulesPerDegreeOfLand;

    private const float SpreadOfHeat = 0.55f;
    private const float WattsPerDegreeBetweenCells = SpreadOfHeat / (PlanetGrid.RadiansPerCell * PlanetGrid.RadiansPerCell);

    private const float GreenhouseEffect = 0.7f;
    private const float StefanBoltzmann = 5.670374e-8f;
    private const float KelvinAtZeroCelsius = 273.15f;

    private const float FractionReflectedBySea = 0.28f;
    private const float FractionReflectedByLand = 0.3f;
    private const float FractionReflectedByIce = 0.5f;
    private const float SeaStartsToFreeze = 0;
    private const float SnowStartsToStay = 2;
    private const float AllIsFrozen = -6;

    private const float DegreesLostAtHighestLand = 15;
    private const float FirstTemperatureAtEquator = 29;
    private const float FirstDegreesLostAtPoles = 35;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<float> _latitudes;
    private readonly ArrayFixed<float> _sunlight;
    private ArrayFixed<float> _seaLevelTemperatures;
    private ArrayFixed<float> _nextSeaLevelTemperatures;
    private readonly ArrayFixed<float> _ice;
    private int _stepOfYear;

    public PlanetClimate(ArrayFixed<float> heights)
    {
        _heights = heights;
        _neighbors = ArrayFixed.Create<PlanetNeighbors>(Memory.Allocator, PlanetGrid.CellCount);
        _latitudes = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _sunlight = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _seaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextSeaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _ice = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        Fill();
    }

    public readonly ReadOnlySpan<float> Ice => _ice.AsSpan();

    public readonly float GetTemperature(int cell)
    {
        return _seaLevelTemperatures[cell] - (_heights[cell] * DegreesLostAtHighestLand);
    }

    public readonly float GetWattsFromNeighbors(int cell)
    {
        return GetWattsFromNeighbors(_seaLevelTemperatures.AsSpan(), _neighbors[cell], _seaLevelTemperatures[cell]);
    }

    public void Step()
    {
        if (_stepOfYear % StepsPerDay == 0)
        {
            PlanetSunlight.Fill(_sunlight.AsSpan(), _latitudes.AsSpan(), (float)_stepOfYear / StepsPerYear);
        }

        ReadOnlySpan<float> heights = _heights.AsSpan();
        ReadOnlySpan<float> temperatures = _seaLevelTemperatures.AsSpan();
        ReadOnlySpan<float> sunlight = _sunlight.AsSpan();
        ReadOnlySpan<PlanetNeighbors> neighbors = _neighbors.AsSpan();
        var nextTemperatures = _nextSeaLevelTemperatures.AsSpan();
        var ice = _ice.AsSpan();
        for (var cell = 0; cell < temperatures.Length; cell++)
        {
            var temperature = temperatures[cell];
            var isSea = heights[cell] == 0;
            var fractionReflected = float.Lerp(isSea ? FractionReflectedBySea : FractionReflectedByLand, FractionReflectedByIce, ice[cell]);
            var watts = sunlight[cell] * (1 - fractionReflected);
            watts -= GetWattsToSpace(temperature);
            watts += GetWattsFromNeighbors(temperatures, neighbors[cell], temperature);
            var next = temperature + (watts * (isSea ? DegreesPerWattOfSea : DegreesPerWattOfLand));
            nextTemperatures[cell] = next;
            ice[cell] = GetIce(next, heights[cell]);
        }

        (_seaLevelTemperatures, _nextSeaLevelTemperatures) = (_nextSeaLevelTemperatures, _seaLevelTemperatures);
        _stepOfYear = (_stepOfYear + 1) % StepsPerYear;
    }

    public void Destroy()
    {
        _neighbors.Destroy();
        _latitudes.Destroy();
        _sunlight.Destroy();
        _seaLevelTemperatures.Destroy();
        _nextSeaLevelTemperatures.Destroy();
        _ice.Destroy();
    }

    private static float GetWattsToSpace(float temperature)
    {
        var kelvin = temperature + KelvinAtZeroCelsius;
        var squared = kelvin * kelvin;
        return StefanBoltzmann * squared * squared / (1 + GreenhouseEffect);
    }

    private static float GetWattsFromNeighbors(
        ReadOnlySpan<float> temperatures,
        PlanetNeighbors neighbors,
        float temperature)
    {
        var sum = temperatures[neighbors.Left] + temperatures[neighbors.Right] + temperatures[neighbors.Below] + temperatures[neighbors.Above];
        return (sum - (4 * temperature)) * WattsPerDegreeBetweenCells;
    }

    private static float GetIce(float seaLevelTemperature, float height)
    {
        var temperature = seaLevelTemperature - (height * DegreesLostAtHighestLand);
        var firstIce = height == 0 ? SeaStartsToFreeze : SnowStartsToStay;
        return Math.Clamp((firstIce - temperature) / (firstIce - AllIsFrozen), 0, 1);
    }

    private readonly void Fill()
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var sineOfLatitude = PlanetGrid.GetCenter(cell).Y;
            var temperature = FirstTemperatureAtEquator - (FirstDegreesLostAtPoles * sineOfLatitude * sineOfLatitude);
            _ = _neighbors.Add(PlanetGrid.GetNeighbors(cell));
            _ = _latitudes.Add(MathF.Asin(sineOfLatitude));
            _ = _sunlight.Add(0);
            _ = _seaLevelTemperatures.Add(temperature);
            _ = _nextSeaLevelTemperatures.Add(temperature);
            _ = _ice.Add(GetIce(temperature, _heights[cell]));
        }
    }
}
