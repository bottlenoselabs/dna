// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct Fates : ISystem
{
    private readonly EntityQuery _fedGrazers;
    private readonly EntityQuery _hungryGrazers;
    private uint _seedCount;

    public Fates(World world)
    {
        _fedGrazers = world.Query<Place, Grazer>().Without<Hungry>();
        _hungryGrazers = world.Query<Place, Grazer, Hungry>();
        _seedCount = 0;
    }

    public void Run(World world)
    {
        ApplyFates(world, _fedGrazers, false);
        ApplyFates(world, _hungryGrazers, true);
        ref var totals = ref world.Get<GrazerTotals>();
        if (!totals.HaveArrived && world.Get<Day>().FractionOfOxygen >= Grazers.OxygenToArrive)
        {
            totals.HaveArrived = Arrive(world);
        }
    }

    public readonly void Destroy()
    {
    }

    private void ApplyFates(
        World world,
        EntityQuery query,
        bool isHungry)
    {
        foreach (var table in query)
        {
            var entities = table.GetEntities();
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            var grazers = table.GetSpan<Grazer>();
            for (var row = 0; row < entities.Length; row++)
            {
                var entity = entities[row];
                ref var grazer = ref grazers[row];
                if (grazer.Fate == Fate.Dies)
                {
                    entity.Destroy();
                    continue;
                }

                if (grazer.Fate == Fate.HasYoung)
                {
                    var carbonOfYoung = grazer.Carbon / 2;
                    grazer.Carbon -= carbonOfYoung;
                    grazer.Fate = Fate.Lives;
                    Add(world, places[row].Cell, carbonOfYoung);
                }

                var isHungryToday = grazer.Gained < 0;
                if (isHungryToday && !isHungry)
                {
                    _ = entity.Add<Hungry>();
                }
                else if (!isHungryToday && isHungry)
                {
                    _ = entity.Remove<Hungry>();
                }
            }
        }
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
                plants[cell] -= Grazers.CarbonOfAGrazer;
                cover[cell] = Plants.GetCover(plants[cell], surface.Shares[cell]);
                Add(world, cell, Grazers.CarbonOfAGrazer);
                arrived++;
            }

            seen++;
        }

        return arrived > 0;
    }

    private void Add(
        World world,
        int cell,
        int carbon)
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
        _ = world.CreateEntity().Set(place).Set(grazer);
    }
}
