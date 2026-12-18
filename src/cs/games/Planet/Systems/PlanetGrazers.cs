// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetGrazers
{
    public const int CarbonOfAGrazer = 1_000_000;
    public const int CarbonToHaveYoung = 2 * CarbonOfAGrazer;
    public const int CarbonWhenStarving = CarbonOfAGrazer / 2;
    public const int AppetitePerDay = CarbonOfAGrazer / 5;
    public const float ShareBreathedPerDay = 0.05f;
    public const float ShareOfPlantsEatenPerDay = 0.005f;
    public const float ColdestToLive = -15;
    public const float HottestToLive = 45;
    public const float OxygenToArrive = 0.018f;
    public const float LeastOxygen = 0.015f;
    public const int DaysToLive = 3 * PlanetClimate.DaysPerYear;
    public const int FirstCount = 100;
    public const float ChanceToMove = 0.5f;
    public const float MoreFoodToMove = 1.2f;

    private const int GrazersPerBatch = 256;
    private const float NearestToEdgeOfCell = 0.15f;

    private readonly EntityComponent<PlanetPlace> _place;
    private readonly EntityComponent<PlanetGrazer> _grazer;
    private readonly EntityTag _hungry;
    private readonly ArrayFixed<float> _heights;
    private readonly ArrayFixed<float> _shares;
    private readonly ArrayFixed<PlanetNeighbors> _neighbors;
    private readonly ArrayFixed<int> _counts;
    private readonly ArrayFixed<int> _foodOfEach;
    private readonly ArrayDynamic<Entity> _dying;
    private readonly ArrayDynamic<Entity> _parents;
    private readonly ArrayDynamic<Entity> _becomingHungry;
    private readonly ArrayDynamic<Entity> _becomingFed;
    private uint _seedCount;
    private int _day;
    private bool _haveArrived;
    private int _count;
    private int _hungryCount;
    private long _carbon;

    public PlanetGrazers(
        ArrayFixed<float> heights,
        in PlanetCells cells)
    {
        _place = Entities.RegisterComponent<PlanetPlace>();
        _grazer = Entities.RegisterComponent<PlanetGrazer>();
        _hungry = Entities.RegisterTag();
        _heights = heights;
        _shares = cells.Shares;
        _neighbors = cells.Neighbors;
        _counts = CreateCellNumbers();
        _foodOfEach = CreateCellNumbers();
        _dying = ArrayDynamic.Create<Entity>(Memory.Allocator);
        _parents = ArrayDynamic.Create<Entity>(Memory.Allocator);
        _becomingHungry = ArrayDynamic.Create<Entity>(Memory.Allocator);
        _becomingFed = ArrayDynamic.Create<Entity>(Memory.Allocator);
    }

    public readonly int Count => _count;

    public readonly int HungryCount => _hungryCount;

    public readonly long Carbon => _carbon;

    public readonly bool HaveArrived => _haveArrived;

    private readonly EntityQuery Query => Entities.Query(_place).With(_grazer);

    public void LiveADay(
        ArrayFixed<int> plants,
        ArrayFixed<float> cover,
        ArrayFixed<float> seaLevelTemperatures,
        float fractionOfOxygen)
    {
        CountInCells();
        var grazingStep = new PlanetGrazingStep
        {
            Counts = _counts,
            Shares = _shares,
            Plants = plants,
            Cover = cover,
            FoodOfEach = _foodOfEach
        };
        var grazing = Jobs.ScheduleBatches(grazingStep, PlanetGrid.CellCount, PlanetClimate.CellsPerBatch);
        var grazersStep = new PlanetGrazersStep
        {
            Place = _place,
            Grazer = _grazer,
            Cells = new PlanetGrazerCells
            {
                Heights = _heights,
                Neighbors = _neighbors,
                SeaLevelTemperatures = seaLevelTemperatures,
                Plants = plants,
                Counts = _counts,
                FoodOfEach = _foodOfEach
            },
            FractionOfOxygen = fractionOfOxygen,
            Day = _day
        };
        Entities.Schedule(grazersStep, Query, GrazersPerBatch, grazing).Wait();
        ApplyFates();
        if (!_haveArrived && fractionOfOxygen >= OxygenToArrive)
        {
            Arrive(plants, cover);
        }

        Measure();
        _day++;
    }

    public readonly int WritePlaces(
        Span<Vector4> places,
        out int firstHungry)
    {
        var count = 0;
        WritePlaces(Query.Without(_hungry), places, ref count);
        firstHungry = count;
        WritePlaces(Query.With(_hungry), places, ref count);
        return count;
    }

    public readonly void Destroy()
    {
        if (Entities.IsInitialized)
        {
            _dying.Clear();
            foreach (var table in Entities.GetTables(Query))
            {
                foreach (var entity in table.GetEntities())
                {
                    _ = _dying.Add(entity);
                }
            }

            foreach (var entity in _dying.AsSpan())
            {
                _ = Entities.Destroy(entity);
            }
        }

        _becomingFed.Destroy();
        _becomingHungry.Destroy();
        _parents.Destroy();
        _dying.Destroy();
        _foodOfEach.Destroy();
        _counts.Destroy();
    }

    internal static int GetFoodOfEach(
        int plants,
        int count)
    {
        var eaten = Math.Min((int)(plants * ShareOfPlantsEatenPerDay), count * AppetitePerDay);
        return eaten / count;
    }

    internal static int GetBreathed(int carbon)
    {
        return (int)(carbon * ShareBreathedPerDay);
    }

    internal static PlanetFate GetFate(
        in PlanetGrazer grazer,
        float temperature,
        float fractionOfOxygen)
    {
        var isStarving = grazer.Carbon < CarbonWhenStarving;
        var isOld = grazer.Days > DaysToLive;
        var isTooColdOrHot = temperature < ColdestToLive || temperature > HottestToLive;
        var isOutOfBreath = fractionOfOxygen < LeastOxygen;
        if (isStarving || isOld || isTooColdOrHot || isOutOfBreath)
        {
            return PlanetFate.Dies;
        }

        return grazer.Carbon >= CarbonToHaveYoung ? PlanetFate.HasYoung : PlanetFate.Lives;
    }

    internal static Vector3 GetDirectionInCell(
        int cell,
        uint random)
    {
        const float span = 1 - (2 * NearestToEdgeOfCell);
        var right = NearestToEdgeOfCell + (span * PlanetNoise.GetFraction(PlanetNoise.Mix(random)));
        var up = NearestToEdgeOfCell + (span * PlanetNoise.GetFraction(PlanetNoise.Mix(random ^ 0x5bd1e995)));
        return PlanetGrid.GetDirection(cell, right, up);
    }

    private static ArrayFixed<int> CreateCellNumbers()
    {
        var numbers = ArrayFixed.Create<int>(Memory.Allocator, PlanetGrid.CellCount);
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            _ = numbers.Add(0);
        }

        return numbers;
    }

    private readonly void CountInCells()
    {
        var counts = _counts.AsSpan();
        counts.Clear();
        foreach (var table in Entities.GetTables(Entities.Query(_place)))
        {
            foreach (ref readonly var place in table.GetSpan(_place))
            {
                counts[place.Cell]++;
            }
        }
    }

    private readonly void WritePlaces(
        in EntityQuery query,
        Span<Vector4> places,
        ref int count)
    {
        ReadOnlySpan<float> heights = _heights.AsSpan();
        foreach (var table in Entities.GetTables(query))
        {
            foreach (ref readonly var place in table.GetSpan(_place))
            {
                if (count == places.Length)
                {
                    return;
                }

                places[count] = new Vector4(place.Direction, heights[place.Cell]);
                count++;
            }
        }
    }

    private void ApplyFates()
    {
        _dying.Clear();
        _parents.Clear();
        _becomingHungry.Clear();
        _becomingFed.Clear();
        FindFates(Query.Without(_hungry), false);
        FindFates(Query.With(_hungry), true);
        foreach (var entity in _dying.AsSpan())
        {
            _ = Entities.Destroy(entity);
        }

        foreach (var entity in _becomingHungry.AsSpan())
        {
            _ = Entities.Add(entity, _hungry);
        }

        foreach (var entity in _becomingFed.AsSpan())
        {
            _ = Entities.Remove(entity, _hungry);
        }

        foreach (var parent in _parents.AsSpan())
        {
            HaveYoung(parent);
        }
    }

    private readonly void FindFates(
        in EntityQuery query,
        bool isHungry)
    {
        foreach (var table in Entities.GetTables(query))
        {
            var entities = table.GetEntities();
            ReadOnlySpan<PlanetGrazer> grazers = table.GetSpan(_grazer);
            for (var row = 0; row < entities.Length; row++)
            {
                ref readonly var grazer = ref grazers[row];
                if (grazer.Fate == PlanetFate.Dies)
                {
                    _ = _dying.Add(entities[row]);
                    continue;
                }

                if (grazer.Fate == PlanetFate.HasYoung)
                {
                    _ = _parents.Add(entities[row]);
                }

                var isHungryToday = grazer.Gained < 0;
                if (isHungryToday && !isHungry)
                {
                    _ = _becomingHungry.Add(entities[row]);
                }
                else if (!isHungryToday && isHungry)
                {
                    _ = _becomingFed.Add(entities[row]);
                }
            }
        }
    }

    private void HaveYoung(Entity parent)
    {
        ref var grazer = ref Entities.Get(parent, _grazer);
        var carbonOfYoung = grazer.Carbon / 2;
        grazer.Carbon -= carbonOfYoung;
        grazer.Fate = PlanetFate.Lives;
        var cell = Entities.Get(parent, _place).Cell;
        Add(cell, carbonOfYoung);
    }

    private void Arrive(
        ArrayFixed<int> plants,
        ArrayFixed<float> cover)
    {
        var cellsWithFood = 0;
        for (var cell = 0; cell < PlanetGrid.CellCount; cell++)
        {
            if (plants[cell] >= CarbonToHaveYoung)
            {
                cellsWithFood++;
            }
        }

        var cellsBetween = Math.Max(cellsWithFood / FirstCount, 1);
        var seen = 0;
        var arrived = 0;
        for (var cell = 0; cell < PlanetGrid.CellCount && arrived < FirstCount; cell++)
        {
            if (plants[cell] < CarbonToHaveYoung)
            {
                continue;
            }

            if (seen % cellsBetween == 0)
            {
                plants[cell] -= CarbonOfAGrazer;
                cover[cell] = PlanetPlants.GetCover(plants[cell], _shares[cell]);
                Add(cell, CarbonOfAGrazer);
                arrived++;
            }

            seen++;
        }

        _haveArrived = arrived > 0;
    }

    private void Add(
        int cell,
        int carbon)
    {
        _seedCount++;
        var seed = PlanetNoise.Mix(_seedCount);
        var place = new PlanetPlace
        {
            Cell = cell,
            Direction = GetDirectionInCell(cell, seed)
        };
        var grazer = new PlanetGrazer
        {
            Carbon = carbon,
            Seed = seed
        };
        _ = Entities.Create(_place, place, _grazer, grazer);
    }

    private void Measure()
    {
        _count = 0;
        _hungryCount = 0;
        _carbon = 0;
        foreach (var table in Entities.GetTables(Query))
        {
            foreach (ref readonly var grazer in table.GetSpan(_grazer))
            {
                _count++;
                _carbon += grazer.Carbon;
            }
        }

        _hungryCount = Entities.CountOf(Query.With(_hungry));
    }
}
