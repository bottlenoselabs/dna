// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Eating : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.8);

    private const int GrazersPerBatch = 256;

    private readonly EntityQuery _places;
    private readonly EntityQuery _grazers;
    private readonly ArrayFixed<int> _counts;
    private readonly ArrayFixed<int> _foodOfEach;

    public Eating(World world)
    {
        _places = world.Query<Place, Grazer>();
        _grazers = world.Query<Place, Grazer>().With<ChildOf>();
        _counts = Grazers.CreateCellNumbers();
        _foodOfEach = Grazers.CreateCellNumbers();
    }

    public void Run(World world)
    {
        CountInCells();
        ref readonly var plants = ref world.Get<Plants>();
        var grazingStep = new GrazingStep
        {
            Counts = _counts,
            Shares = world.Get<Cells>().Shares,
            PlantCarbon = plants.Carbon,
            PlantCover = plants.Cover,
            FoodOfEach = _foodOfEach
        };
        var grazing = Jobs.ScheduleBatches(grazingStep, Grid.CellCount, Climate.CellsPerBatch);
        var grazersStep = new GrazersStep
        {
            Counts = _counts,
            FoodOfEach = _foodOfEach
        };
        world.Schedule(grazersStep, _grazers, GrazersPerBatch, grazing).Wait();
    }

    public void Destroy()
    {
        _foodOfEach.Destroy();
        _counts.Destroy();
    }

    private void CountInCells()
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
}
