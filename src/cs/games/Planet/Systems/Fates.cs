// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Fates : ISystem
{
    private readonly EntityQuery _grazers;
    private uint _seedCount;

    public Fates(World world)
    {
        _grazers = world.Query<Place, Grazer>().With<ChildOf>();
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
        if (!totals.HaveArrived && world.Get<Day>().FractionOfOxygen >= Grazers.OxygenToArrive)
        {
            totals.HaveArrived = Arrive(world);
        }
    }

    public readonly void Destroy()
    {
    }

    private bool Arrive(World world)
    {
        ref readonly var surface = ref world.Get<Surface>();
        var plants = surface.PlantCarbon;
        var cover = surface.PlantCover;
        var cellsWithFood = 0;
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            if (plants[cell] >= Grazers.CarbonToHaveYoung)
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
            if (plants[cell] < Grazers.CarbonToHaveYoung)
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
                herd = world.CreateEntity().Set(new Herd { Home = cells[middle] });
            }

            var cell = cells[index];
            plants[cell] -= Grazers.CarbonOfAGrazer;
            cover[cell] = Plants.GetCover(plants[cell], surface.Shares[cell]);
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
