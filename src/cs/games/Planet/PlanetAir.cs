// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetAir
{
    public const float SeaEvaporationPerDay = 15;
    public const float PlantEvaporationPerDay = 5;
    public const float SpreadPerStep = 0.02f;
    public const float FractionOfExcessRainedPerStep = 0.1f;
    public const float WetnessChangePerStep = PlanetClimate.DaysPerStep / DaysOfWetness;
    public const long EarthsAirAsCarbon = 2_130_000_000_000_000;
    public const float PressureOfEarthsAir = 101_325;
    public const float FractionOfEarthsAir = 0.005f;
    public const long AllTheAir = (long)(EarthsAirAsCarbon * (double)FractionOfEarthsAir);
    public const float FirstCarbonDioxide = 60;
    public const long FirstCarbon = (long)(FirstCarbonDioxide / (double)PressureOfEarthsAir * EarthsAirAsCarbon);
    public const long FirstOxygen = AllTheAir / 100;

    private const float DaysOfWetness = 30;
    private const float MoistureAtFifteenDegrees = 25;
    private const float MoistureGrowthPerDegree = 0.065f;
    private const float LeastMoisture = 0.5f;
    private const float FirstFractionOfCapacity = 0.75f;
    private const int LatitudeBandCount = 90;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<Vector3> _centers;
    private readonly ArrayFixed<PlanetWindPlace> _places;
    private readonly ArrayFixed<int> _bands;
    private readonly ArrayFixed<float> _cellsInBands;
    private readonly ArrayFixed<float> _temperaturesOfBands;
    private readonly ArrayFixed<Vector3> _winds;
    private readonly ArrayFixed<Vector4> _flowsOut;
    private readonly ArrayFixed<PlanetAirFlow> _flows;
    private readonly ArrayFixed<float> _rainStartsAt;
    private ArrayFixed<float> _moisture;
    private ArrayFixed<float> _nextMoisture;
    private readonly ArrayFixed<float> _wetness;
    private ArrayFixed<float> _clouds;
    private ArrayFixed<float> _nextClouds;
    private readonly ArrayFixed<float> _cloudsOfDay;

    public PlanetAir(
        ArrayFixed<float> heights,
        in PlanetCells cells)
    {
        _heights = heights;
        _neighbors = cells.Neighbors;
        _centers = cells.Centers;
        _places = ArrayFixed.Create<PlanetWindPlace>(Memory.Allocator, PlanetGrid.CellCount);
        _bands = ArrayFixed.Create<int>(Memory.Allocator, PlanetGrid.CellCount);
        _cellsInBands = ArrayFixed.Create<float>(Memory.Allocator, LatitudeBandCount);
        _temperaturesOfBands = ArrayFixed.Create<float>(Memory.Allocator, LatitudeBandCount);
        _winds = ArrayFixed.Create<Vector3>(Memory.Allocator, PlanetGrid.CellCount);
        _flowsOut = ArrayFixed.Create<Vector4>(Memory.Allocator, PlanetGrid.CellCount);
        _flows = ArrayFixed.Create<PlanetAirFlow>(Memory.Allocator, PlanetGrid.CellCount);
        _rainStartsAt = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _moisture = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextMoisture = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _wetness = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _clouds = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextClouds = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _cloudsOfDay = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        Fill();
    }

    public readonly ArrayFixed<float> Wetness => _wetness;

    public readonly ReadOnlySpan<Vector3> Winds => _winds.AsSpan();

    public readonly ReadOnlySpan<float> Clouds => _clouds.AsSpan();

    public readonly ReadOnlySpan<float> CloudsOfDay => _cloudsOfDay.AsSpan();

    public readonly float GetMoisture(int cell)
    {
        return _moisture[cell];
    }

    public readonly float GetMoistureMovedByWind(int cell)
    {
        return GetMoistureMovedByWind(_moisture.AsSpan(), _flows[cell], _neighbors[cell], _moisture[cell]);
    }

    public readonly Job ScheduleStep(
        int stepInRun,
        in PlanetClimate climate,
        ArrayFixed<float> plants,
        Job after)
    {
        var airStep = new PlanetAirStep
        {
            Heights = _heights,
            SeaLevelTemperatures = climate.GetSeaLevelTemperatures(stepInRun),
            Neighbors = _neighbors,
            Flows = _flows,
            RainStartsAt = _rainStartsAt,
            Plants = plants,
            Moisture = GetMoistureOfStep(stepInRun),
            NextMoisture = GetNextMoistureOfStep(stepInRun),
            Wetness = _wetness,
            NextClouds = GetNextCloudsOfStep(stepInRun),
            CloudsOfDay = _cloudsOfDay
        };
        return Jobs.ScheduleBatches(airStep, PlanetGrid.CellCount, PlanetClimate.CellsPerBatch, after);
    }

    public void UpdateWind(
        ArrayFixed<float> temperaturesOfDay,
        Vector3 sunDirection)
    {
        MeasureBands(temperaturesOfDay.AsSpan());
        var windStep = CreateWindStep(temperaturesOfDay, sunDirection);
        var windJob = Jobs.ScheduleBatches(windStep, PlanetGrid.CellCount, PlanetClimate.CellsPerBatch);
        Jobs.ScheduleBatches(CreateFlowStep(), PlanetGrid.CellCount, PlanetClimate.CellsPerBatch, windJob).Wait();
    }

    public void EndRun(int count)
    {
        if (count % 2 == 1)
        {
            (_moisture, _nextMoisture) = (_nextMoisture, _moisture);
            (_clouds, _nextClouds) = (_nextClouds, _clouds);
        }
    }

    public void Destroy()
    {
        _places.Destroy();
        _bands.Destroy();
        _cellsInBands.Destroy();
        _temperaturesOfBands.Destroy();
        _winds.Destroy();
        _flowsOut.Destroy();
        _flows.Destroy();
        _rainStartsAt.Destroy();
        _moisture.Destroy();
        _nextMoisture.Destroy();
        _wetness.Destroy();
        _clouds.Destroy();
        _nextClouds.Destroy();
        _cloudsOfDay.Destroy();
    }

    public readonly ArrayFixed<float> GetMoistureOfStep(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _moisture : _nextMoisture;
    }

    public readonly ArrayFixed<float> GetNextMoistureOfStep(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _nextMoisture : _moisture;
    }

    public readonly ArrayFixed<float> GetCloudsOfStep(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _clouds : _nextClouds;
    }

    public readonly ArrayFixed<float> GetNextCloudsOfStep(int stepInRun)
    {
        return stepInRun % 2 == 0 ? _nextClouds : _clouds;
    }

    internal static float GetFirstMoisture(float temperature)
    {
        return FirstFractionOfCapacity * GetCapacity(temperature);
    }

    internal static float GetPressure(long amount)
    {
        return (float)(amount * (double)PressureOfEarthsAir / EarthsAirAsCarbon);
    }

    internal static float GetCapacity(float temperature)
    {
        var capacity = MoistureAtFifteenDegrees * Maths.Exp(MoistureGrowthPerDegree * (temperature - 15));
        return Math.Max(capacity, LeastMoisture);
    }

    internal static float GetMoistureMovedByWind(
        ReadOnlySpan<float> moisture,
        in PlanetAirFlow flow,
        in PlanetNeighbors neighbors,
        float moistureOfCell)
    {
        var comingIn = (flow.InFromLeft * moisture[neighbors.Left]) + (flow.InFromRight * moisture[neighbors.Right]) + (flow.InFromBelow * moisture[neighbors.Below]) + (flow.InFromAbove * moisture[neighbors.Above]);
        return comingIn - (flow.Out * moistureOfCell);
    }

    private readonly PlanetWindStep CreateWindStep(
        ArrayFixed<float> temperaturesOfDay,
        Vector3 sunDirection)
    {
        return new PlanetWindStep
        {
            LatitudeOfRisingAir = PlanetWind.GetLatitudeOfRisingAir(sunDirection),
            Centers = _centers,
            Places = _places,
            Neighbors = _neighbors,
            Heights = _heights,
            Bands = _bands,
            TemperaturesOfBands = _temperaturesOfBands,
            TemperaturesOfDay = temperaturesOfDay,
            Winds = _winds,
            FlowsOut = _flowsOut,
            RainStartsAt = _rainStartsAt
        };
    }

    private readonly PlanetAirFlowStep CreateFlowStep()
    {
        return new PlanetAirFlowStep
        {
            Neighbors = _neighbors,
            FlowsOut = _flowsOut,
            Flows = _flows
        };
    }

    private readonly void MeasureBands(ReadOnlySpan<float> temperaturesOfDay)
    {
        var temperaturesOfBands = _temperaturesOfBands.AsSpan();
        temperaturesOfBands.Clear();
        ReadOnlySpan<int> bands = _bands.AsSpan();
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            temperaturesOfBands[bands[cell]] += temperaturesOfDay[cell];
        }

        for (var band = 0; band < LatitudeBandCount; band++)
        {
            temperaturesOfBands[band] /= Math.Max(_cellsInBands[band], 1);
        }
    }

    private readonly void Fill()
    {
        var firstTemperatures = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        for (var band = 0; band < LatitudeBandCount; band++)
        {
            _ = _cellsInBands.Add(0);
            _ = _temperaturesOfBands.Add(0);
        }

        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var center = _centers[cell];
            var place = PlanetWindPlace.Create(_centers.AsSpan(), cell, _neighbors[cell]);
            _ = _places.Add(place);
            var latitude = place.Latitude;
            var band = Math.Clamp((int)(((latitude / MathF.PI) + 0.5f) * LatitudeBandCount), 0, LatitudeBandCount - 1);
            _ = _bands.Add(band);
            _cellsInBands[band] += 1;
            var seaLevelTemperature = PlanetClimate.GetFirstSeaLevelTemperature(center);
            _ = firstTemperatures.Add(seaLevelTemperature);
            _ = _winds.Add(default);
            _ = _flowsOut.Add(default);
            _ = _flows.Add(default);
            _ = _rainStartsAt.Add(0);
            var temperature = PlanetClimate.GetTemperature(seaLevelTemperature, _heights[cell]);
            var moisture = GetFirstMoisture(temperature);
            _ = _moisture.Add(moisture);
            _ = _nextMoisture.Add(moisture);
            _ = _wetness.Add(0);
            var clouds = PlanetClouds.GetCover(moisture, GetCapacity(temperature));
            _ = _clouds.Add(clouds);
            _ = _nextClouds.Add(clouds);
            _ = _cloudsOfDay.Add(clouds);
        }

        MeasureBands(firstTemperatures.AsSpan());
        CreateWindStep(firstTemperatures, PlanetSun.GetDirection(0)).Execute(0, PlanetGrid.CellCount);
        CreateFlowStep().Execute(0, PlanetGrid.CellCount);
        firstTemperatures.Destroy();
    }
}
