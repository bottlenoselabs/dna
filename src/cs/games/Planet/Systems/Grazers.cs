// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Grazers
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
    public const int DaysToLive = 3 * Climate.DaysPerYear;
    public const int FirstCount = 100;
    public const float ChanceToMove = 0.5f;
    public const float MoreFoodToMove = 1.2f;

    private const int GrazersPerBatch = 256;
    private const float NearestToEdgeOfCell = 0.15f;

    private readonly World _world;
    private readonly EntityQuery _places;
    private readonly EntityQuery _grazers;
    private readonly EntityQuery _fedGrazers;
    private readonly EntityQuery _hungryGrazers;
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

    public Grazers(World world)
    {
        _world = world;
        _places = world.Query<Place>();
        _grazers = world.Query<Place, Grazer>();
        _fedGrazers = _grazers.Without<Hungry>();
        _hungryGrazers = _grazers.With<Hungry>();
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

    public void LiveADay(float fractionOfOxygen)
    {
        CountInCells();
        ref readonly var surface = ref _world.Get<Surface>();
        var grazingStep = new GrazingStep
        {
            Counts = _counts,
            Shares = surface.Shares,
            PlantCarbon = surface.PlantCarbon,
            PlantCover = surface.PlantCover,
            FoodOfEach = _foodOfEach
        };
        var grazing = Jobs.ScheduleBatches(grazingStep, Grid.CellCount, Climate.CellsPerBatch);
        var grazersStep = new GrazersStep
        {
            Counts = _counts,
            FoodOfEach = _foodOfEach,
            FractionOfOxygen = fractionOfOxygen,
            Day = _day
        };
        _world.Schedule(grazersStep, _grazers, GrazersPerBatch, grazing).Wait();
        ApplyFates();
        if (!_haveArrived && fractionOfOxygen >= OxygenToArrive)
        {
            Arrive(surface);
        }

        Measure();
        _day++;
    }

    public readonly int WritePlaces(
        Span<Vector4> places,
        out int firstHungry)
    {
        var count = 0;
        WritePlaces(_fedGrazers, places, ref count);
        firstHungry = count;
        WritePlaces(_hungryGrazers, places, ref count);
        return count;
    }

    public readonly void Destroy()
    {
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

    internal static Fate GetFate(
        in Grazer grazer,
        float temperature,
        float fractionOfOxygen)
    {
        var isStarving = grazer.Carbon < CarbonWhenStarving;
        var isOld = grazer.Days > DaysToLive;
        var isTooColdOrHot = temperature < ColdestToLive || temperature > HottestToLive;
        var isOutOfBreath = fractionOfOxygen < LeastOxygen;
        if (isStarving || isOld || isTooColdOrHot || isOutOfBreath)
        {
            return Fate.Dies;
        }

        return grazer.Carbon >= CarbonToHaveYoung ? Fate.HasYoung : Fate.Lives;
    }

    internal static Vector3 GetDirectionInCell(
        int cell,
        uint random)
    {
        const float span = 1 - (2 * NearestToEdgeOfCell);
        var right = NearestToEdgeOfCell + (span * Noise.GetFraction(Noise.Mix(random)));
        var up = NearestToEdgeOfCell + (span * Noise.GetFraction(Noise.Mix(random ^ 0x5bd1e995)));
        return Grid.GetDirection(cell, right, up);
    }

    private static ArrayFixed<int> CreateCellNumbers()
    {
        var numbers = ArrayFixed.Create<int>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = numbers.Add(0);
        }

        return numbers;
    }

    private readonly void CountInCells()
    {
        var counts = _counts.AsSpan();
        counts.Clear();
        foreach (var table in _places)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                counts[place.Cell]++;
            }
        }
    }

    private readonly void WritePlaces(
        EntityQuery query,
        Span<Vector4> places,
        ref int count)
    {
        ReadOnlySpan<float> heights = _world.Get<Surface>().Heights.AsSpan();
        foreach (var table in query)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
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
        FindFates(_fedGrazers, false);
        FindFates(_hungryGrazers, true);
        foreach (var entity in _dying.AsSpan())
        {
            entity.Destroy();
        }

        foreach (var entity in _becomingHungry.AsSpan())
        {
            _ = entity.Add<Hungry>();
        }

        foreach (var entity in _becomingFed.AsSpan())
        {
            _ = entity.Remove<Hungry>();
        }

        foreach (var parent in _parents.AsSpan())
        {
            HaveYoung(parent);
        }
    }

    private readonly void FindFates(
        EntityQuery query,
        bool isHungry)
    {
        foreach (var table in query)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<Grazer> grazers = table.GetSpan<Grazer>();
            for (var row = 0; row < entities.Length; row++)
            {
                ref readonly var grazer = ref grazers[row];
                if (grazer.Fate == Fate.Dies)
                {
                    _ = _dying.Add(entities[row]);
                    continue;
                }

                if (grazer.Fate == Fate.HasYoung)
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
        ref var grazer = ref parent.Get<Grazer>();
        var carbonOfYoung = grazer.Carbon / 2;
        grazer.Carbon -= carbonOfYoung;
        grazer.Fate = Fate.Lives;
        var cell = parent.Get<Place>().Cell;
        Add(cell, carbonOfYoung);
    }

    private void Arrive(in Surface surface)
    {
        var plants = surface.PlantCarbon;
        var cover = surface.PlantCover;
        var cellsWithFood = 0;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            if (plants[cell] >= CarbonToHaveYoung)
            {
                cellsWithFood++;
            }
        }

        var cellsBetween = Math.Max(cellsWithFood / FirstCount, 1);
        var seen = 0;
        var arrived = 0;
        for (var cell = 0; cell < Grid.CellCount && arrived < FirstCount; cell++)
        {
            if (plants[cell] < CarbonToHaveYoung)
            {
                continue;
            }

            if (seen % cellsBetween == 0)
            {
                plants[cell] -= CarbonOfAGrazer;
                cover[cell] = Plants.GetCover(plants[cell], surface.Shares[cell]);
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
        var seed = Noise.Mix(_seedCount);
        var place = new Place
        {
            Cell = cell,
            Direction = GetDirectionInCell(cell, seed)
        };
        var grazer = new Grazer
        {
            Carbon = carbon,
            Seed = seed
        };
        _ = _world.CreateEntity().Set(place).Set(grazer);
    }

    private void Measure()
    {
        _count = 0;
        _hungryCount = 0;
        _carbon = 0;
        foreach (var table in _grazers)
        {
            foreach (ref readonly var grazer in table.GetSpan<Grazer>())
            {
                _count++;
                _carbon += grazer.Carbon;
            }
        }

        _hungryCount = _hungryGrazers.Count;
    }
}
