// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetClimate
{
    public const int DaysPerYear = 360;
    public const int StepsPerDay = 40;
    public const int StepsPerYear = DaysPerYear * StepsPerDay;

    private const int CellsPerBatch = 1024;

    private const float SecondsPerYear = 31_557_600;
    private const float SecondsPerStep = SecondsPerYear / StepsPerYear;

    private const float JoulesPerDegreeOfSea = 6e7f;
    private const float JoulesPerDegreeOfLand = 1.2e7f;
    internal const float DegreesPerWattOfSea = SecondsPerStep / JoulesPerDegreeOfSea;
    internal const float DegreesPerWattOfLand = SecondsPerStep / JoulesPerDegreeOfLand;

    private const float SpreadOfHeat = 0.55f;
    private const float WattsPerDegreeBetweenCells = SpreadOfHeat / (PlanetGrid.RadiansPerCell * PlanetGrid.RadiansPerCell);

    private const float GreenhouseEffect = 0.7f;
    private const float StefanBoltzmann = 5.670374e-8f;
    private const float KelvinAtZeroCelsius = 273.15f;

    internal const float FractionReflectedBySea = 0.28f;
    internal const float FractionReflectedByLand = 0.3f;
    internal const float FractionReflectedByIce = 0.5f;
    private const float SeaStartsToFreeze = 0;
    private const float SnowStartsToStay = 2;
    private const float AllIsFrozen = -6;

    private const float DegreesLostAtHighestLand = 15;
    private const float FirstTemperatureAtEquator = 29;
    private const float FirstDegreesLostAtPoles = 35;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<Vector3> _centers;
    private readonly ArrayFixed<float> _shares;
    private ArrayFixed<float> _seaLevelTemperatures;
    private ArrayFixed<float> _nextSeaLevelTemperatures;
    private readonly ArrayFixed<float> _ice;
    private readonly ArrayFixed<float> _iceOfDay;
    private int _stepOfYear;

    public PlanetClimate(ArrayFixed<float> heights)
    {
        _heights = heights;
        _neighbors = ArrayFixed.Create<PlanetNeighbors>(Memory.Allocator, PlanetGrid.CellCount);
        _centers = ArrayFixed.Create<Vector3>(Memory.Allocator, PlanetGrid.CellCount);
        _shares = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _seaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextSeaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _ice = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _iceOfDay = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        Fill();
        Measure();
    }

    public long StepCount { get; private set; }

    public float AverageTemperature { get; private set; }

    public float FractionOfIce { get; private set; }

    public readonly ReadOnlySpan<float> Ice => _ice.AsSpan();

    public readonly ReadOnlySpan<float> IceOfDay => _iceOfDay.AsSpan();

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return PlanetSun.GetDirection((_stepOfYear + fractionOfStep) / StepsPerDay);
    }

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
        _ = Step(1);
    }

    public int Step(int maximumCount)
    {
        var count = Math.Min(maximumCount, StepsPerDay - (_stepOfYear % StepsPerDay));
        var job = default(Job);
        for (var step = 0; step < count; step++)
        {
            var isEven = step % 2 == 0;
            var stepOfYear = (_stepOfYear + step) % StepsPerYear;
            var cellsStep = new PlanetClimateCellsStep
            {
                SunDirection = PlanetSun.GetDirection((stepOfYear + 0.5f) / StepsPerDay),
                Heights = _heights,
                Temperatures = isEven ? _seaLevelTemperatures : _nextSeaLevelTemperatures,
                Centers = _centers,
                Neighbors = _neighbors,
                NextTemperatures = isEven ? _nextSeaLevelTemperatures : _seaLevelTemperatures,
                Ice = _ice,
                IceOfDay = _iceOfDay
            };
            job = Jobs.ScheduleBatches(cellsStep, PlanetGrid.CellCount, CellsPerBatch, job);
        }

        job.Wait();
        if (count % 2 == 1)
        {
            (_seaLevelTemperatures, _nextSeaLevelTemperatures) = (_nextSeaLevelTemperatures, _seaLevelTemperatures);
        }

        _stepOfYear = (_stepOfYear + count) % StepsPerYear;
        StepCount += count;
        if (_stepOfYear % StepsPerDay == 0)
        {
            Measure();
        }

        return count;
    }

    public void Destroy()
    {
        _neighbors.Destroy();
        _centers.Destroy();
        _shares.Destroy();
        _seaLevelTemperatures.Destroy();
        _nextSeaLevelTemperatures.Destroy();
        _ice.Destroy();
        _iceOfDay.Destroy();
    }

    internal static float GetWattsToSpace(float temperature)
    {
        var kelvin = temperature + KelvinAtZeroCelsius;
        var squared = kelvin * kelvin;
        return StefanBoltzmann * squared * squared / (1 + GreenhouseEffect);
    }

    internal static float GetWattsFromNeighbors(
        ReadOnlySpan<float> temperatures,
        PlanetNeighbors neighbors,
        float temperature)
    {
        var sum = temperatures[neighbors.Left] + temperatures[neighbors.Right] + temperatures[neighbors.Below] + temperatures[neighbors.Above];
        return (sum - (4 * temperature)) * WattsPerDegreeBetweenCells;
    }

    internal static float GetIce(float seaLevelTemperature, float height)
    {
        var temperature = seaLevelTemperature - (height * DegreesLostAtHighestLand);
        var firstIce = height == 0 ? SeaStartsToFreeze : SnowStartsToStay;
        return Math.Clamp((firstIce - temperature) / (firstIce - AllIsFrozen), 0, 1);
    }

    private void Measure()
    {
        ReadOnlySpan<float> shares = _shares.AsSpan();
        ReadOnlySpan<float> ice = _ice.AsSpan();
        var temperature = 0f;
        var fractionOfIce = 0f;
        for (var cell = 0; cell < shares.Length; cell++)
        {
            temperature += shares[cell] * GetTemperature(cell);
            fractionOfIce += shares[cell] * ice[cell];
        }

        AverageTemperature = temperature;
        FractionOfIce = fractionOfIce;
    }

    private readonly void Fill()
    {
        var totalArea = 0f;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            totalArea += PlanetGrid.GetArea(cell);
        }

        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var center = PlanetGrid.GetCenter(cell);
            var sineOfLatitude = center.Y;
            var temperature = FirstTemperatureAtEquator - (FirstDegreesLostAtPoles * sineOfLatitude * sineOfLatitude);
            _ = _neighbors.Add(PlanetGrid.GetNeighbors(cell));
            _ = _centers.Add(center);
            _ = _shares.Add(PlanetGrid.GetArea(cell) / totalArea);
            _ = _seaLevelTemperatures.Add(temperature);
            _ = _nextSeaLevelTemperatures.Add(temperature);
            _ = _ice.Add(GetIce(temperature, _heights[cell]));
            _ = _iceOfDay.Add(_ice[cell]);
        }
    }
}
