// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetClimate
{
    public const int DaysPerYear = 360;
    public const int StepsPerDay = 40;
    public const int StepsPerYear = DaysPerYear * StepsPerDay;

    public const int CellsPerBatch = 512;
    public const float DaysPerStep = 1f / StepsPerDay;

    private const float SecondsPerYear = 31_557_600;
    internal const float SecondsPerStep = SecondsPerYear / StepsPerYear;

    private const float JoulesPerDegreeOfSea = 6e7f;
    private const float JoulesPerDegreeOfLand = 1.2e7f;
    internal const float DegreesPerWattOfSea = SecondsPerStep / JoulesPerDegreeOfSea;
    internal const float DegreesPerWattOfLand = SecondsPerStep / JoulesPerDegreeOfLand;

    private const float SpreadOfHeat = 0.55f;
    private const float WattsPerDegreeBetweenCells = SpreadOfHeat / (PlanetGrid.RadiansPerCell * PlanetGrid.RadiansPerCell);


    internal const float FractionReflectedBySea = 0.06f;
    internal const float FractionReflectedByLand = 0.3f;
    internal const float FractionReflectedByPlants = 0.15f;
    internal const float FractionReflectedByIce = 0.6f;
    private const float SeaStartsToFreeze = 0;
    private const float SnowStartsToStay = 2;
    private const float AllIsFrozen = -6;

    private const float DegreesLostAtHighestLand = 15;
    private const float FirstTemperatureAtEquator = 30.5f;
    private const float FirstDegreesLostAtPoles = 35;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<float> _plants;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<Vector3> _centers;
    private ArrayFixed<float> _seaLevelTemperatures;
    private ArrayFixed<float> _nextSeaLevelTemperatures;
    private readonly ArrayFixed<float> _ice;
    private readonly ArrayFixed<float> _iceOfDay;
    private readonly ArrayFixed<float> _temperaturesOfDay;
    private readonly ArrayFixed<PlanetLayerTemperatures> _layerTemperatures;
    private int _stepOfYear;
    private float _fractionLetThroughByCarbonDioxide;

    public PlanetClimate(
        ArrayFixed<float> heights,
        in PlanetCells cells,
        ArrayFixed<float> plants)
    {
        _heights = heights;
        _plants = plants;
        _neighbors = cells.Neighbors;
        _centers = cells.Centers;
        _seaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextSeaLevelTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _ice = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _iceOfDay = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _temperaturesOfDay = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _layerTemperatures = ArrayFixed.Create<PlanetLayerTemperatures>(Memory.Allocator, PlanetGrid.CellCount);
        _fractionLetThroughByCarbonDioxide = PlanetLayers.GetFractionLetThroughByCarbonDioxide(PlanetAir.FirstCarbonDioxide);
        Fill();
    }

    public long StepCount { get; private set; }

    public readonly float FractionLetThroughByCarbonDioxide => _fractionLetThroughByCarbonDioxide;

    public readonly int StepsLeftInDay => StepsPerDay - (_stepOfYear % StepsPerDay);

    public readonly ArrayFixed<float> IceOfCells => _ice;

    public readonly ReadOnlySpan<float> Ice => _ice.AsSpan();

    public readonly ReadOnlySpan<float> IceOfDay => _iceOfDay.AsSpan();

    public readonly ArrayFixed<float> SeaLevelTemperaturesOfDay => _temperaturesOfDay;

    public readonly Vector3 GetSunDirection(float fractionOfStep)
    {
        return PlanetSun.GetDirection((_stepOfYear + fractionOfStep) / StepsPerDay);
    }

    public readonly float GetTemperature(int cell)
    {
        return GetTemperature(_seaLevelTemperatures[cell], _heights[cell]);
    }

    public readonly ArrayFixed<float> GetSeaLevelTemperatures(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _seaLevelTemperatures : _nextSeaLevelTemperatures;
    }

    public readonly ArrayFixed<float> GetNextSeaLevelTemperatures(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _nextSeaLevelTemperatures : _seaLevelTemperatures;
    }

    public readonly PlanetLayerTemperatures GetLayerTemperatures(int cell)
    {
        return _layerTemperatures[cell];
    }

    public readonly float GetWattsFromNeighbors(int cell)
    {
        return GetWattsFromNeighbors(_seaLevelTemperatures.AsSpan(), _neighbors[cell], _seaLevelTemperatures[cell]);
    }

    public readonly Job ScheduleStep(
        int stepInRun,
        ArrayFixed<float> moisture,
        ArrayFixed<float> clouds,
        Job after)
    {
        var stepOfYear = (_stepOfYear + stepInRun) % StepsPerYear;
        var cellsStep = new PlanetClimateCellsStep
        {
            SunDirection = PlanetSun.GetDirection((stepOfYear + 0.5f) / StepsPerDay),
            FractionLetThroughByCarbonDioxide = _fractionLetThroughByCarbonDioxide,
            Moisture = moisture,
            LayerTemperatures = _layerTemperatures,
            Heights = _heights,
            Plants = _plants,
            Temperatures = GetSeaLevelTemperatures(stepInRun),
            Centers = _centers,
            Neighbors = _neighbors,
            NextTemperatures = GetNextSeaLevelTemperatures(stepInRun),
            Ice = _ice,
            IceOfDay = _iceOfDay,
            TemperaturesOfDay = _temperaturesOfDay,
            Clouds = clouds
        };
        return Jobs.ScheduleBatches(cellsStep, PlanetGrid.CellCount, CellsPerBatch, after);
    }

    public void SetCarbonDioxide(float carbonDioxide)
    {
        _fractionLetThroughByCarbonDioxide = PlanetLayers.GetFractionLetThroughByCarbonDioxide(carbonDioxide);
    }

    public void EndRun(int count)
    {
        if (count % 2 == 1)
        {
            (_seaLevelTemperatures, _nextSeaLevelTemperatures) = (_nextSeaLevelTemperatures, _seaLevelTemperatures);
        }

        _stepOfYear = (_stepOfYear + count) % StepsPerYear;
        StepCount += count;
    }

    public void Destroy()
    {
        _seaLevelTemperatures.Destroy();
        _nextSeaLevelTemperatures.Destroy();
        _ice.Destroy();
        _iceOfDay.Destroy();
        _temperaturesOfDay.Destroy();
        _layerTemperatures.Destroy();
    }

    internal static float GetWattsFromNeighbors(
        ReadOnlySpan<float> temperatures,
        PlanetNeighbors neighbors,
        float temperature)
    {
        var sum = temperatures[neighbors.Left] + temperatures[neighbors.Right] + temperatures[neighbors.Below] + temperatures[neighbors.Above];
        return (sum - (4 * temperature)) * WattsPerDegreeBetweenCells;
    }

    internal static float GetFirstSeaLevelTemperature(Vector3 center)
    {
        var sineOfLatitude = center.Y;
        return FirstTemperatureAtEquator - (FirstDegreesLostAtPoles * sineOfLatitude * sineOfLatitude);
    }

    internal static float GetTemperature(
        float seaLevelTemperature,
        float height)
    {
        return seaLevelTemperature - (height * DegreesLostAtHighestLand);
    }

    internal static float GetIce(float seaLevelTemperature, float height)
    {
        var temperature = GetTemperature(seaLevelTemperature, height);
        var firstIce = height == 0 ? SeaStartsToFreeze : SnowStartsToStay;
        return Math.Clamp((firstIce - temperature) / (firstIce - AllIsFrozen), 0, 1);
    }

    private readonly void Fill()
    {
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var temperature = GetFirstSeaLevelTemperature(_centers[cell]);
            _ = _seaLevelTemperatures.Add(temperature);
            _ = _nextSeaLevelTemperatures.Add(temperature);
            _ = _ice.Add(GetIce(temperature, _heights[cell]));
            _ = _iceOfDay.Add(_ice[cell]);
            _ = _temperaturesOfDay.Add(temperature);
            var moisture = PlanetAir.GetFirstMoisture(GetTemperature(temperature, _heights[cell]));
            var clouds = PlanetClouds.GetCover(moisture, temperature, _heights[cell]);
            var fractionAbsorbed = PlanetLayers.GetFractionAbsorbed(_fractionLetThroughByCarbonDioxide, moisture, clouds);
            _ = _layerTemperatures.Add(PlanetLayers.GetBalanced(temperature, fractionAbsorbed));
        }
    }
}
