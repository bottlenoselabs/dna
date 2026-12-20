// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Eating : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.4);

    private readonly EntityQuery _places;

    public Eating(World world)
    {
        _places = world.Query<Place, Grazer>();
    }

    public void Run(World world)
    {
        ref readonly var grazing = ref world.Get<Grazing>();
        CountInCells(grazing.Counts);
        ref readonly var plants = ref world.Get<Plants>();
        var grazingStep = new GrazingStep
        {
            Counts = grazing.Counts,
            Shares = world.Get<Cells>().Shares,
            PlantCarbon = plants.Carbon,
            PlantCover = plants.Cover,
            FoodOfEach = grazing.FoodOfEach
        };
        Jobs.ScheduleBatches(grazingStep, Grid.CellCount, Climate.CellsPerBatch).Wait();
    }

    public void Destroy()
    {
    }

    private readonly void CountInCells(ArrayFixed<int> countsOfCells)
    {
        var counts = countsOfCells.AsSpan();
        counts.Clear();
        foreach (var table in _places)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                counts[place.Cell]++;
            }
        }
    }
}
