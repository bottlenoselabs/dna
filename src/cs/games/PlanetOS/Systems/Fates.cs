// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal struct Fates : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.3);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    private readonly EntityQuery _grazers;
    private readonly EntityQuery _herds;
    private readonly ArrayDynamic<Vector3> _middles;
    private uint _seedCount;

    public Fates(World world)
    {
        _grazers = world.Query<Place, Grazer>().With<ChildOf>();
        _herds = world.Query<Herd>();
        _middles = ArrayDynamic.Create<Vector3>(Memory.Allocator);
        _seedCount = 0;
    }

    public void Run(World world)
    {
        foreach (var table in _grazers)
        {
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            var herds = table.GetTargets<ChildOf>();
            var grazers = table.GetSpan<Grazer>();
            for (var row = 0; row < grazers.Length; row++)
            {
                ref var grazer = ref grazers[row];
                if (grazer.Fate != Fate.HasYoung)
                {
                    continue;
                }

                var carbonOfYoung = grazer.Carbon / 2;
                grazer.Carbon -= carbonOfYoung;
                grazer.Fate = Fate.Lives;
                Add(world, places[row].Cell, carbonOfYoung, herds[row]);
            }
        }

        ref var totals = ref world.Get<GrazerTotals>();
        ref readonly var day = ref world.Get<Day>();
        if (!totals.HaveArrived && day.FractionOfOxygen >= Grazers.OxygenToArrive)
        {
            totals.HaveArrived = Arrive(world);
        }
        else if (totals.HaveArrived && day.Number % Grazers.DaysBetweenMigrations == 0)
        {
            Migrate(world);
        }
    }

    public readonly void Destroy()
    {
        _middles.Destroy();
    }

    private void Migrate(World world)
    {
        ref readonly var cellsOfPlanet = ref world.Get<Cells>();
        ReadOnlySpan<Ground> ground = cellsOfPlanet.Ground;
        _middles.Clear();
        foreach (var table in _herds)
        {
            foreach (ref readonly var herd in table.GetSpan<Herd>())
            {
                _ = _middles.Add(ground[herd.Middle].Center);
            }
        }

        var plants = cellsOfPlanet.Table.GetSpan<PlantCarbon>();
        var cover = cellsOfPlanet.Table.GetSpan<PlantCover>();
        var best = -1;
        var most = Grazers.CarbonToMigrateTo;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            if (plants[cell].Value <= most || ground[cell].Height == 0 || IsNearAHerd(ground[cell].Center))
            {
                continue;
            }

            best = cell;
            most = plants[cell].Value;
        }

        if (best < 0)
        {
            return;
        }

        var migrating = new Herd
        {
            Middle = best
        };
        var migrated = world.CreateEntity().Set(migrating);
        ref readonly var neighbors = ref cellsOfPlanet.Neighbors[best];
        Span<int> cells = [best, neighbors.Left, neighbors.Right, neighbors.Below, neighbors.Above];
        for (var index = 0; index < Grazers.MigratingCount; index++)
        {
            var cell = cells[index % cells.Length];
            if (ground[cell].Height == 0)
            {
                cell = best;
            }

            plants[cell].Value -= Grazers.CarbonOfAGrazer;
            cover[cell].Value = Plants.GetCover(plants[cell].Value, ground[cell].Share);
            Add(world, cell, Grazers.CarbonOfAGrazer, migrated);
        }
    }

    private readonly bool IsNearAHerd(Vector3 center)
    {
        foreach (ref readonly var middle in _middles.AsSpan())
        {
            if (Vector3.DistanceSquared(center, middle) < Grazers.FarthestFromHerd * Grazers.FarthestFromHerd)
            {
                return true;
            }
        }

        return false;
    }

    private bool Arrive(World world)
    {
        ref readonly var cellsOfPlanet = ref world.Get<Cells>();
        ReadOnlySpan<Ground> ground = cellsOfPlanet.Ground;
        var plants = cellsOfPlanet.Table.GetSpan<PlantCarbon>();
        var cover = cellsOfPlanet.Table.GetSpan<PlantCover>();
        var cellsWithFood = 0;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            if (plants[cell].Value >= Grazers.CarbonToHaveYoung)
            {
                cellsWithFood++;
            }
        }

        var cellsBetween = Math.Max(cellsWithFood / Grazers.FirstCount, 1);
        Span<int> cells = stackalloc int[Grazers.FirstCount];
        var seen = 0;
        var arrived = 0;
        for (var cell = 0; cell < Grid.CellCount && arrived < Grazers.FirstCount; cell++)
        {
            if (plants[cell].Value < Grazers.CarbonToHaveYoung)
            {
                continue;
            }

            if (seen % cellsBetween == 0)
            {
                cells[arrived] = cell;
                arrived++;
            }

            seen++;
        }

        const int grazersPerHerd = Grazers.FirstCount / Grazers.HerdCount;
        var herd = default(Entity);
        for (var index = 0; index < arrived; index++)
        {
            if (index % grazersPerHerd == 0)
            {
                var middle = Math.Min(index + (grazersPerHerd / 2), arrived - 1);
                var arriving = new Herd
                {
                    Middle = cells[middle]
                };
                herd = world.CreateEntity().Set(arriving);
            }

            var cell = cells[index];
            plants[cell].Value -= Grazers.CarbonOfAGrazer;
            cover[cell].Value = Plants.GetCover(plants[cell].Value, ground[cell].Share);
            Add(world, cell, Grazers.CarbonOfAGrazer, herd);
        }

        return arrived > 0;
    }

    private void Add(
        World world,
        int cell,
        int carbon,
        Entity herd)
    {
        _seedCount++;
        var seed = Noise.Mix(_seedCount);
        var place = new Place
        {
            Cell = cell,
            Direction = Grazers.GetDirectionInCell(cell, seed)
        };
        var grazer = new Grazer
        {
            Carbon = carbon,
            Seed = seed
        };
        _ = world.CreateEntity().Set(place).Set(grazer).Add<ChildOf>(herd);
    }
}
