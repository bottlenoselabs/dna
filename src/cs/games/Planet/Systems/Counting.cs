// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct Counting : ISystem
{
    private readonly EntityQuery _grazers;
    private readonly EntityQuery _hungryGrazers;
    private readonly EntityQuery _herds;

    public Counting(World world)
    {
        _grazers = world.Query<Place, Grazer>();
        _hungryGrazers = _grazers.With<Hungry>();
        _herds = world.Query<Herd>();
    }

    public void Run(World world)
    {
        ref var totals = ref world.Get<GrazerTotals>();
        totals.Count = 0;
        totals.Carbon = 0;
        foreach (var table in _grazers)
        {
            foreach (ref readonly var grazer in table.GetSpan<Grazer>())
            {
                totals.Count++;
                totals.Carbon += grazer.Carbon;
            }
        }

        totals.HungryCount = _hungryGrazers.Count;
        totals.HerdCount = CountHerds();
    }

    public void Destroy()
    {
    }

    private readonly int CountHerds()
    {
        foreach (var table in _herds)
        {
            foreach (ref var herd in table.GetSpan<Herd>())
            {
                herd.Count = 0;
            }
        }

        foreach (var table in _grazers.With<ChildOf>())
        {
            foreach (var herd in table.GetTargets<ChildOf>())
            {
                herd.Get<Herd>().Count++;
            }
        }

        var herdCount = 0;
        foreach (var table in _herds)
        {
            var herds = table.GetEntities();
            ReadOnlySpan<Herd> counts = table.GetSpan<Herd>();
            for (var row = 0; row < herds.Length; row++)
            {
                if (counts[row].Count == 0)
                {
                    herds[row].Destroy();
                }
                else
                {
                    herdCount++;
                }
            }
        }

        return herdCount;
    }
}
