// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GrazersStep : IEntityJob
{
    public ArrayFixed<int> Counts { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        var entities = table.GetEntities();
        var herds = table.GetTargets<ChildOf>();
        var places = table.GetSpan<Place>();
        var grazers = table.GetSpan<Grazer>();
        ref readonly var surface = ref table.GetSingleton<Surface>();
        ref readonly var day = ref table.GetSingleton<Day>();
        ReadOnlySpan<float> heights = surface.Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = surface.SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<int> foodOfEach = FoodOfEach.AsSpan();
        for (var row = start; row < end; row++)
        {
            ref var grazer = ref grazers[row];
            ref var place = ref places[row];
            var cell = place.Cell;
            var food = foodOfEach[cell];
            grazer.Gained = food - Grazers.GetBreathed(grazer.Carbon);
            grazer.Carbon += grazer.Gained;
            grazer.Days++;
            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell], heights[cell]);
            grazer.Fate = Grazers.GetFate(grazer, temperature, day.FractionOfOxygen);
            var entity = entities[row];
            if (grazer.Fate == Fate.Dies)
            {
                entity.Destroy();
                continue;
            }

            MoveTowardFood(surface, ref place, herds[row].Get<Herd>().Middle, grazer.Seed ^ (uint)day.Number, food);
            var isHungry = grazer.Gained < 0;
            if (isHungry && !entity.Has<Hungry>())
            {
                _ = entity.Add<Hungry>();
            }
            else if (!isHungry && entity.Has<Hungry>())
            {
                _ = entity.Remove<Hungry>();
            }
        }
    }

    private static void MoveTowardHerd(
        in Surface surface,
        in Neighbors neighbors,
        int middle,
        ref int best)
    {
        var middleCenter = Grid.GetCenter(middle);
        var nearest = Vector3.DistanceSquared(Grid.GetCenter(best), middleCenter);
        if (nearest <= Grazers.FarthestFromHerd * Grazers.FarthestFromHerd)
        {
            return;
        }

        FindNearerHerd(surface, neighbors.Left, middleCenter, ref best, ref nearest);
        FindNearerHerd(surface, neighbors.Right, middleCenter, ref best, ref nearest);
        FindNearerHerd(surface, neighbors.Below, middleCenter, ref best, ref nearest);
        FindNearerHerd(surface, neighbors.Above, middleCenter, ref best, ref nearest);
    }

    private static void FindNearerHerd(
        in Surface surface,
        int cell,
        Vector3 middleCenter,
        ref int best,
        ref float nearest)
    {
        if (surface.Heights[cell] == 0)
        {
            return;
        }

        var distance = Vector3.DistanceSquared(Grid.GetCenter(cell), middleCenter);
        if (distance < nearest)
        {
            best = cell;
            nearest = distance;
        }
    }

    private void MoveTowardFood(
        in Surface surface,
        ref Place place,
        int middle,
        uint seed,
        int food)
    {
        var random = Noise.Mix(seed);
        if (Noise.GetFraction(random) >= Grazers.ChanceToMove)
        {
            return;
        }

        ref readonly var neighbors = ref surface.Neighbors.AsSpan()[place.Cell];
        var best = place.Cell;
        var mostFood = food * Grazers.MoreFoodToMove;
        FindMoreFood(surface, neighbors.Left, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Right, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Below, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Above, ref best, ref mostFood);
        if (best == place.Cell)
        {
            MoveTowardHerd(surface, neighbors, middle, ref best);
        }
        if (best != place.Cell)
        {
            place.Cell = best;
            place.Direction = Grazers.GetDirectionInCell(best, random);
        }
    }

    private void FindMoreFood(
        in Surface surface,
        int cell,
        ref int best,
        ref float mostFood)
    {
        if (surface.Heights[cell] == 0)
        {
            return;
        }

        var food = Grazers.GetFoodOfEach(surface.PlantCarbon[cell], Counts[cell] + 1);
        if (food > mostFood)
        {
            best = cell;
            mostFood = food;
        }
    }
}
