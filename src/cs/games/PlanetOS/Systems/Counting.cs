// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Counting : ISystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.3);

    public static int ProgressesPerRun => Climate.StepsPerDay;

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
        totals.HerdCount = CountHerds(world, out totals.LargestHerdCount);
    }

    public void Destroy()
    {
    }

    private static Vector3 GetAcross(Vector3 direction)
    {
        var across = Vector3.Cross(direction, Vector3.UnitY);
        return across.LengthSquared() > 0.01f ? across : Vector3.Cross(direction, Vector3.UnitX);
    }

    private readonly void Split()
    {
        foreach (var table in _grazers.With<ChildOf>())
        {
            var entities = table.GetEntities();
            var herds = table.GetTargets<ChildOf>();
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            for (var row = 0; row < entities.Length; row++)
            {
                ref readonly var herd = ref herds[row].Get<Herd>();
                if (herd.Splitting.IsNone)
                {
                    continue;
                }

                var middle = Vector3.Normalize(herd.Direction);
                if (Vector3.Dot(places[row].Direction - middle, GetAcross(middle)) > 0)
                {
                    _ = entities[row].Add<ChildOf>(herd.Splitting);
                }
            }
        }
    }

    private readonly int CountHerds(
        World world,
        out int largestCount)
    {
        foreach (var table in _herds)
        {
            foreach (ref var herd in table.GetSpan<Herd>())
            {
                herd.Count = 0;
                herd.Direction = Vector3.Zero;
                herd.Nearest = float.MaxValue;
                herd.Splitting = default;
            }
        }

        foreach (var table in _grazers.With<ChildOf>())
        {
            var herds = table.GetTargets<ChildOf>();
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            for (var row = 0; row < herds.Length; row++)
            {
                ref var herd = ref herds[row].Get<Herd>();
                herd.Count++;
                herd.Direction += places[row].Direction;
            }
        }

        foreach (var table in _grazers.With<ChildOf>())
        {
            var herds = table.GetTargets<ChildOf>();
            ReadOnlySpan<Place> places = table.GetSpan<Place>();
            for (var row = 0; row < herds.Length; row++)
            {
                ref var herd = ref herds[row].Get<Herd>();
                var distance = Vector3.DistanceSquared(Vector3.Normalize(herd.Direction), places[row].Direction);
                if (distance < herd.Nearest)
                {
                    herd.Nearest = distance;
                    herd.Middle = places[row].Cell;
                }
            }
        }

        var herdCount = 0;
        var isSplitting = false;
        largestCount = 0;
        foreach (var table in _herds)
        {
            var entities = table.GetEntities();
            var herds = table.GetSpan<Herd>();
            for (var row = 0; row < entities.Length; row++)
            {
                ref var herd = ref herds[row];
                if (herd.Count == 0)
                {
                    entities[row].Destroy();
                    continue;
                }

                herdCount++;
                largestCount = Math.Max(largestCount, herd.Count);
                if (herd.Count > Grazers.LargestHerd)
                {
                    var split = new Herd
                    {
                        Middle = herd.Middle
                    };
                    herd.Splitting = world.CreateEntity().Set(split);
                    isSplitting = true;
                }
            }
        }

        if (isSplitting)
        {
            Split();
        }

        return herdCount;
    }
}
