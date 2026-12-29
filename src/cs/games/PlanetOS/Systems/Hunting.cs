// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Hunting : ISystem
{
    public static float BudgetShare => 0.025f;

    public static int ProgressesPerRun => Climate.StepsPerDay;

    private const uint SeedBeforeTheFirst = 1u << 31;
    private const int NotSearched = -2;

    private readonly EntityQuery _grazers;
    private readonly EntityQuery _hunters;
    private readonly EntityQuery _herds;

    [NotState]
    private readonly ArrayFrozen<int> _cellStarts;

    [NotState]
    private readonly ArrayFrozen<int> _cellEnds;

    [NotState]
    private readonly ArrayFrozen<int> _searched;

    [NotState]
    private readonly ArrayFrozen<int> _searchQueue;

    [NotState]
    private readonly ArrayFrozen<int> _nearestGrazers;

    private uint _seedCount;
    private int _searchCount;

    public Hunting(World world)
    {
        _grazers = world.Query<Place, Grazer>();
        _hunters = world.Query<Place, Hunter>();
        _herds = world.Query<Herd>();
        _cellStarts = ArrayFrozen.Create<int>(Memory.Allocator, Grid.CellCount);
        _cellEnds = ArrayFrozen.Create<int>(Memory.Allocator, Grid.CellCount);
        _searched = ArrayFrozen.Create<int>(Memory.Allocator, Grid.CellCount);
        _searchQueue = ArrayFrozen.Create<int>(Memory.Allocator, Grid.CellCount);
        _nearestGrazers = ArrayFrozen.Create<int>(Memory.Allocator, Grid.CellCount);
        _seedCount = SeedBeforeTheFirst;
        _searchCount = 0;
    }

    public void Run(World world)
    {
        var grazersByCell = PutGrazersInCells();
        ReadOnlySpan<Entity> grazers = grazersByCell.AsSpan();
        _nearestGrazers.AsSpan().Fill(NotSearched);
        ref readonly var cells = ref world.Get<Cells>();
        ReadOnlySpan<SeaLevelTemperatureOfDay> seaLevelTemperatures = cells.Table.GetSpan<SeaLevelTemperatureOfDay>();
        ref readonly var day = ref world.Get<Day>();
        var largestHerd = FindLargestHerd();
        var count = 0;
        var carbon = 0L;
        foreach (var table in _hunters)
        {
            var entities = table.GetEntities();
            var places = table.GetSpan<Place>();
            var hunters = table.GetSpan<Hunter>();
            for (var row = 0; row < entities.Length; row++)
            {
                var entity = entities[row];
                ref var hunter = ref hunters[row];
                ref var place = ref places[row];
                hunter.Days++;
                hunter.DaysSinceMeal++;
                hunter.Carbon -= Hunters.GetBreathed(hunter.Carbon);
                var temperature = Climate.GetTemperature(seaLevelTemperatures[place.Cell].Value, cells.Ground[place.Cell].Height);
                var fate = Hunters.GetFate(hunter, temperature, day.FractionOfOxygen);
                if (fate == Fate.Dies)
                {
                    entity.Destroy();
                    continue;
                }

                var herd = entity.GetTarget<Follows>();
                if (herd.IsNone && !largestHerd.IsNone)
                {
                    herd = largestHerd;
                    _ = entity.Add<Follows>(herd);
                }

                if (hunter.DaysSinceMeal >= Hunters.DaysBetweenMeals)
                {
                    Hunt(cells, grazers, herd, ref hunter, ref place, RandomGenerator.Create(hunter.Seed, (ulong)day.Number));
                }

                if (hunter.Carbon >= Hunters.CarbonToHaveYoung)
                {
                    var carbonOfYoung = hunter.Carbon / 2;
                    hunter.Carbon -= carbonOfYoung;
                    Add(world, place.Cell, carbonOfYoung, herd);
                    count++;
                    carbon += carbonOfYoung;
                }

                count++;
                carbon += hunter.Carbon;
            }
        }

        ref var totals = ref world.Get<HunterTotals>();
        if (count == 0 && grazers.Length >= Hunters.GrazersToArrive)
        {
            var arrived = Arrive(world);
            totals.HaveArrived = arrived > 0;
            count += arrived;
            carbon += (long)arrived * Hunters.CarbonOfAHunter;
        }

        totals.Count = count;
        totals.Carbon = carbon;
        grazersByCell.Destroy();
    }

    public readonly void Destroy()
    {
        _nearestGrazers.Destroy();
        _searchQueue.Destroy();
        _searched.Destroy();
        _cellEnds.Destroy();
        _cellStarts.Destroy();
    }

    private readonly Entity FindLargestHerd()
    {
        var largest = default(Entity);
        var most = 0;
        foreach (var table in _herds)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<Herd> herds = table.GetSpan<Herd>();
            for (var row = 0; row < entities.Length; row++)
            {
                if (herds[row].Count > most)
                {
                    largest = entities[row];
                    most = herds[row].Count;
                }
            }
        }

        return largest;
    }

    private readonly ArrayFrozen<Entity> PutGrazersInCells()
    {
        var starts = _cellStarts.AsSpan();
        var ends = _cellEnds.AsSpan();
        ends.Clear();
        foreach (var table in _grazers)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                ends[place.Cell]++;
            }
        }

        var start = 0;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            starts[cell] = start;
            start += ends[cell];
            ends[cell] = starts[cell];
        }

        var grazersByCell = Memory.LocalStack.CreateArrayFrozen<Entity>(_grazers.Count);
        var sorted = grazersByCell.AsSpan();
        foreach (var table in _grazers)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            for (var row = 0; row < entities.Length; row++)
            {
                sorted[ends[places[row].Cell]] = entities[row];
                ends[places[row].Cell]++;
            }
        }

        return grazersByCell;
    }

    private void Hunt(
        in Cells cells,
        ReadOnlySpan<Entity> grazersByCell,
        Entity herd,
        ref Hunter hunter,
        ref Place place,
        RandomGenerator random)
    {
        for (var move = 0; move <= Hunters.MovesPerDay; move++)
        {
            ref readonly var neighbors = ref cells.Neighbors[place.Cell];
            var prey = default(Entity);
            var chance = 0f;
            FindPrey(grazersByCell, place.Cell, ref prey, ref chance);
            FindPrey(grazersByCell, neighbors.Left, ref prey, ref chance);
            FindPrey(grazersByCell, neighbors.Right, ref prey, ref chance);
            FindPrey(grazersByCell, neighbors.Below, ref prey, ref chance);
            FindPrey(grazersByCell, neighbors.Above, ref prey, ref chance);
            if (!prey.IsNone)
            {
                ref readonly var preyPlace = ref prey.Get<Place>();
                place.Cell = preyPlace.Cell;
                place.Direction = preyPlace.Direction;
                if (random.GetFraction() < chance)
                {
                    ref var grazer = ref prey.Get<Grazer>();
                    hunter.Carbon += (int)(grazer.Carbon * Hunters.ShareOfPreyKept);
                    hunter.DaysSinceMeal = 0;
                    grazer.Fate = Fate.Dies;
                    prey.Destroy();
                }

                return;
            }

            if (move == Hunters.MovesPerDay)
            {
                return;
            }

            var next = FindMostGrazers(cells, neighbors, place.Cell);
            if (next == place.Cell)
            {
                var nearest = FindNearestGrazers(cells, place.Cell);
                var target = nearest >= 0 ? nearest : (herd.IsNone ? place.Cell : herd.Get<Herd>().Middle);
                next = GetCellTowards(cells, neighbors, place.Cell, target);
            }

            if (next == place.Cell)
            {
                next = GetLandNear(cells, neighbors, place.Cell, ref random);
            }

            place.Cell = next;
            place.Direction = Grazers.GetDirectionInCell(next, ref random);
        }
    }

    private readonly void FindPrey(
        ReadOnlySpan<Entity> grazersByCell,
        int cell,
        ref Entity prey,
        ref float chance)
    {
        var start = _cellStarts[cell];
        var end = _cellEnds[cell];
        var isStray = end - start == 1;
        for (var index = start; index < end; index++)
        {
            var grazer = grazersByCell[index];
            if (grazer.Get<Grazer>().Fate == Fate.Dies)
            {
                continue;
            }

            var chanceToCatch = Hunters.GetChanceToCatch(grazer.Has<Hungry>(), isStray);
            if (chanceToCatch > chance)
            {
                prey = grazer;
                chance = chanceToCatch;
            }
        }
    }

    private int FindNearestGrazers(
        in Cells cells,
        int cell)
    {
        var nearest = _nearestGrazers.AsSpan();
        if (nearest[cell] == NotSearched)
        {
            nearest[cell] = SearchForGrazers(cells, cell);
        }

        return nearest[cell];
    }

    private int SearchForGrazers(
        in Cells cells,
        int cell)
    {
        _searchCount++;
        var searched = _searched.AsSpan();
        var queue = _searchQueue.AsSpan();
        ReadOnlySpan<Neighbors> allNeighbors = cells.Neighbors;
        ReadOnlySpan<Ground> ground = cells.Ground;
        ReadOnlySpan<int> cellStarts = _cellStarts.AsSpan();
        ReadOnlySpan<int> cellEnds = _cellEnds.AsSpan();
        searched[cell] = _searchCount;
        queue[0] = cell;
        var start = 0;
        var end = 1;
        for (var distance = 0; distance < Hunters.FarthestSensed && start < end; distance++)
        {
            var ringEnd = end;
            for (var index = start; index < ringEnd; index++)
            {
                ref readonly var neighbors = ref allNeighbors[queue[index]];
                Search(ground, searched, neighbors.Left, queue, ref end);
                Search(ground, searched, neighbors.Right, queue, ref end);
                Search(ground, searched, neighbors.Below, queue, ref end);
                Search(ground, searched, neighbors.Above, queue, ref end);
            }

            for (var index = ringEnd; index < end; index++)
            {
                if (cellEnds[queue[index]] > cellStarts[queue[index]])
                {
                    return queue[index];
                }
            }

            start = ringEnd;
        }

        return -1;
    }

    private readonly void Search(
        ReadOnlySpan<Ground> ground,
        Span<int> searched,
        int cell,
        Span<int> queue,
        ref int end)
    {
        if (searched[cell] == _searchCount || ground[cell].Height == 0)
        {
            return;
        }

        searched[cell] = _searchCount;
        queue[end] = cell;
        end++;
    }

    private readonly int FindMostGrazers(
        in Cells cells,
        in Neighbors neighbors,
        int cell)
    {
        var best = cell;
        var most = 0;
        FindMoreGrazers(cells, neighbors.Left, ref best, ref most);
        FindMoreGrazers(cells, neighbors.Right, ref best, ref most);
        FindMoreGrazers(cells, neighbors.Below, ref best, ref most);
        FindMoreGrazers(cells, neighbors.Above, ref best, ref most);
        return best;
    }

    private readonly void FindMoreGrazers(
        in Cells cells,
        int cell,
        ref int best,
        ref int most)
    {
        var count = _cellEnds[cell] - _cellStarts[cell];
        if (cells.Ground[cell].Height > 0 && count > most)
        {
            best = cell;
            most = count;
        }
    }

    private static int GetLandNear(
        in Cells cells,
        in Neighbors neighbors,
        int cell,
        ref RandomGenerator random)
    {
        var first = random.GetCount(0, 3);
        for (var turn = 0; turn < 4; turn++)
        {
            var near = ((first + turn) % 4) switch
            {
                0 => neighbors.Left,
                1 => neighbors.Right,
                2 => neighbors.Below,
                _ => neighbors.Above
            };
            if (cells.Ground[near].Height > 0)
            {
                return near;
            }
        }

        return cell;
    }

    private static int GetCellTowards(
        in Cells cells,
        in Neighbors neighbors,
        int cell,
        int target)
    {
        var targetCenter = cells.Ground[target].Center;
        var best = cell;
        var nearest = Vector3.DistanceSquared(cells.Ground[cell].Center, targetCenter);
        FindNearer(cells, neighbors.Left, targetCenter, ref best, ref nearest);
        FindNearer(cells, neighbors.Right, targetCenter, ref best, ref nearest);
        FindNearer(cells, neighbors.Below, targetCenter, ref best, ref nearest);
        FindNearer(cells, neighbors.Above, targetCenter, ref best, ref nearest);
        return best;
    }

    private static void FindNearer(
        in Cells cells,
        int cell,
        Vector3 targetCenter,
        ref int best,
        ref float nearest)
    {
        if (cells.Ground[cell].Height == 0)
        {
            return;
        }

        var distance = Vector3.DistanceSquared(cells.Ground[cell].Center, targetCenter);
        if (distance < nearest)
        {
            best = cell;
            nearest = distance;
        }
    }

    private int Arrive(World world)
    {
        Span<Entity> herds = stackalloc Entity[Grazers.HerdCount];
        var herdCount = 0;
        foreach (var table in _herds)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<Herd> found = table.GetSpan<Herd>();
            for (var row = 0; row < entities.Length && herdCount < herds.Length; row++)
            {
                if (found[row].Count > 0)
                {
                    herds[herdCount] = entities[row];
                    herdCount++;
                }
            }
        }

        if (herdCount == 0)
        {
            return 0;
        }

        for (var index = 0; index < Hunters.FirstCount; index++)
        {
            var herd = herds[index % herdCount];
            Add(world, herd.Get<Herd>().Middle, Hunters.CarbonOfAHunter, herd);
        }

        return Hunters.FirstCount;
    }

    private void Add(
        World world,
        int cell,
        int carbon,
        Entity herd)
    {
        _seedCount++;
        var random = RandomGenerator.Create(_seedCount);
        var place = new Place
        {
            Cell = cell,
            Direction = Grazers.GetDirectionInCell(cell, ref random)
        };
        var hunter = new Hunter
        {
            Carbon = carbon,
            Seed = _seedCount
        };
        var entity = world.CreateEntity().Set(place).Set(hunter);
        if (!herd.IsNone && herd.IsAlive)
        {
            _ = entity.Add<Follows>(herd);
        }
    }
}
