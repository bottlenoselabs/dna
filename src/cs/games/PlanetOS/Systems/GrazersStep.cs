// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GrazersStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.6);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var entities = table.GetEntities();
        var herds = table.GetTargets<ChildOf>();
        var places = table.GetSpan<Place>();
        var grazers = table.GetSpan<Grazer>();
        ref readonly var cells = ref table.GetSingleton<Cells>();
        ref readonly var day = ref table.GetSingleton<Day>();
        ReadOnlySpan<Ground> ground = cells.Ground;
        ReadOnlySpan<SeaLevelTemperatureOfDay> seaLevelTemperatures = cells.Table.GetSpan<SeaLevelTemperatureOfDay>();
        ReadOnlySpan<PlantCarbon> carbon = cells.Table.GetSpan<PlantCarbon>();
        ReadOnlySpan<Grazing> grazing = cells.Table.GetSpan<Grazing>();
        for (var row = start; row < end; row++)
        {
            ref var grazer = ref grazers[row];
            ref var place = ref places[row];
            var cell = place.Cell;
            var food = grazing[cell].FoodOfEach;
            grazer.Gained = food - Grazers.GetBreathed(grazer.Carbon);
            grazer.Carbon += grazer.Gained;
            grazer.Days++;
            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell].Value, ground[cell].Height);
            grazer.Fate = Grazers.GetFate(grazer, temperature, day.FractionOfOxygen);
            var entity = entities[row];
            if (grazer.Fate == Fate.Dies)
            {
                entity.Destroy();
                continue;
            }

            MoveTowardFood(
                cells,
                carbon,
                grazing,
                ref place,
                herds[row].Get<Herd>().Middle,
                grazer.Seed ^ (uint)day.Number,
                food);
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
        in Cells cells,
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

        FindNearerHerd(cells, neighbors.Left, middleCenter, ref best, ref nearest);
        FindNearerHerd(cells, neighbors.Right, middleCenter, ref best, ref nearest);
        FindNearerHerd(cells, neighbors.Below, middleCenter, ref best, ref nearest);
        FindNearerHerd(cells, neighbors.Above, middleCenter, ref best, ref nearest);
    }

    private static void FindNearerHerd(
        in Cells cells,
        int cell,
        Vector3 middleCenter,
        ref int best,
        ref float nearest)
    {
        if (cells.Ground[cell].Height == 0)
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

    private static void MoveTowardFood(
        in Cells cells,
        ReadOnlySpan<PlantCarbon> carbon,
        ReadOnlySpan<Grazing> grazing,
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

        ref readonly var neighbors = ref cells.Neighbors[place.Cell];
        var best = place.Cell;
        var mostFood = food * Grazers.MoreFoodToMove;
        FindMoreFood(
            cells,
            carbon,
            grazing,
            neighbors.Left,
            ref best,
            ref mostFood);
        FindMoreFood(
            cells,
            carbon,
            grazing,
            neighbors.Right,
            ref best,
            ref mostFood);
        FindMoreFood(
            cells,
            carbon,
            grazing,
            neighbors.Below,
            ref best,
            ref mostFood);
        FindMoreFood(
            cells,
            carbon,
            grazing,
            neighbors.Above,
            ref best,
            ref mostFood);
        if (best == place.Cell)
        {
            MoveTowardHerd(cells, neighbors, middle, ref best);
        }
        if (best != place.Cell)
        {
            place.Cell = best;
            place.Direction = Grazers.GetDirectionInCell(best, random);
        }
    }

    private static void FindMoreFood(
        in Cells cells,
        ReadOnlySpan<PlantCarbon> carbon,
        ReadOnlySpan<Grazing> grazing,
        int cell,
        ref int best,
        ref float mostFood)
    {
        if (cells.Ground[cell].Height == 0)
        {
            return;
        }

        var food = Grazers.GetFoodOfEach(carbon[cell].Value, grazing[cell].Count + 1);
        if (food > mostFood)
        {
            best = cell;
            mostFood = food;
        }
    }
}
