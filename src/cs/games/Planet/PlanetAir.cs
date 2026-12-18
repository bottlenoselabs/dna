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
    public const float CellsMovedByWindPerStep = 0.08f;
    public const float RadiansPerDayOfFastestWind = CellsMovedByWindPerStep * PlanetClimate.StepsPerDay * PlanetGrid.RadiansPerCell;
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
    private const float RainStartsOnAverage = 0.8f;
    private const float RainStartsSoonerOrLater = 0.15f;
    private const float RisingAndSinkingAirPerRadian = 6;
    private const float WindBandsPerRadian = 3;

    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<Vector3> _winds;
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
        _winds = ArrayFixed.Create<Vector3>(Memory.Allocator, PlanetGrid.CellCount);
        _flows = ArrayFixed.Create<PlanetAirFlow>(Memory.Allocator, PlanetGrid.CellCount);
        _rainStartsAt = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _moisture = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextMoisture = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _wetness = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _clouds = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _nextClouds = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        _cloudsOfDay = ArrayFixed.Create<float>(Memory.Allocator, PlanetGrid.CellCount);
        Fill(cells);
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
        _winds.Destroy();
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

    private static Vector3 GetWind(Vector3 center)
    {
        var latitude = Maths.Asin(center.Y);
        var east = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, center));
        var eastwardSpeed = -Maths.Cos(WindBandsPerRadian * latitude);
        return east * eastwardSpeed;
    }

    private static float GetFlowTowards(
        Vector3 center,
        Vector3 wind,
        Vector3 neighborCenter)
    {
        var towardsNeighbor = neighborCenter - center;
        var alongTheGround = towardsNeighbor - (center * Vector3.Dot(towardsNeighbor, center));
        var direction = Vector3.Normalize(alongTheGround);
        return Math.Max(Vector3.Dot(wind, direction), 0) * CellsMovedByWindPerStep;
    }

    private static float GetFlowFrom(
        ReadOnlySpan<Vector4> flowsOut,
        ReadOnlySpan<PlanetNeighbors> neighbors,
        int neighbor,
        int cell)
    {
        var neighborsOfNeighbor = neighbors[neighbor];
        var flowsOfNeighbor = flowsOut[neighbor];
        if (neighborsOfNeighbor.Left == cell)
        {
            return flowsOfNeighbor.X;
        }

        if (neighborsOfNeighbor.Right == cell)
        {
            return flowsOfNeighbor.Y;
        }

        if (neighborsOfNeighbor.Below == cell)
        {
            return flowsOfNeighbor.Z;
        }

        return neighborsOfNeighbor.Above == cell ? flowsOfNeighbor.W : 0;
    }

    private readonly void Fill(in PlanetCells cells)
    {
        ReadOnlySpan<Vector3> centers = cells.Centers.AsSpan();
        ReadOnlySpan<PlanetNeighbors> neighbors = _neighbors.AsSpan();
        var flowsOut = ArrayFixed.Create<Vector4>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var center = centers[cell];
            var wind = GetWind(center);
            _ = _winds.Add(wind);
            var cellNeighbors = neighbors[cell];
            _ = flowsOut.Add(new Vector4(
                GetFlowTowards(center, wind, centers[cellNeighbors.Left]),
                GetFlowTowards(center, wind, centers[cellNeighbors.Right]),
                GetFlowTowards(center, wind, centers[cellNeighbors.Below]),
                GetFlowTowards(center, wind, centers[cellNeighbors.Above])));
        }

        ReadOnlySpan<Vector4> flowsOutOfCells = flowsOut.AsSpan();
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            var center = centers[cell];
            var cellNeighbors = neighbors[cell];
            var flowOut = flowsOutOfCells[cell];
            var flow = new PlanetAirFlow
            {
                InFromLeft = GetFlowFrom(flowsOutOfCells, neighbors, cellNeighbors.Left, cell),
                InFromRight = GetFlowFrom(flowsOutOfCells, neighbors, cellNeighbors.Right, cell),
                InFromBelow = GetFlowFrom(flowsOutOfCells, neighbors, cellNeighbors.Below, cell),
                InFromAbove = GetFlowFrom(flowsOutOfCells, neighbors, cellNeighbors.Above, cell),
                Out = flowOut.X + flowOut.Y + flowOut.Z + flowOut.W
            };
            _ = _flows.Add(flow);
            var latitude = Maths.Asin(center.Y);
            _ = _rainStartsAt.Add(RainStartsOnAverage - (RainStartsSoonerOrLater * Maths.Cos(RisingAndSinkingAirPerRadian * latitude)));
            var temperature = PlanetClimate.GetTemperature(PlanetClimate.GetFirstSeaLevelTemperature(center), _heights[cell]);
            var moisture = GetFirstMoisture(temperature);
            _ = _moisture.Add(moisture);
            _ = _nextMoisture.Add(moisture);
            _ = _wetness.Add(0);
            var clouds = PlanetClouds.GetCover(moisture, GetCapacity(temperature));
            _ = _clouds.Add(clouds);
            _ = _nextClouds.Add(clouds);
            _ = _cloudsOfDay.Add(clouds);
        }

        flowsOut.Destroy();
    }
}
