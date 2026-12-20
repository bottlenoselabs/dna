// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Eating : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    private readonly EntityQuery _places;

    public Eating(World world)
    {
        _places = world.Query<Place, Grazer>();
    }

    public void Run(World world)
    {
        var grazing = world.Get<Cells>().Table.GetSpan<Grazing>();
        foreach (ref var grazingOfCell in grazing)
        {
            grazingOfCell.Count = 0;
        }

        foreach (var table in _places)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                grazing[place.Cell].Count++;
            }
        }
    }

    public void Destroy()
    {
    }
}
