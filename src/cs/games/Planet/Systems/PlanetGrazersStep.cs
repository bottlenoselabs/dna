// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetGrazersStep : IEntityJob
{
    public EntityComponent<PlanetPlace> Place { get; init; }

    public EntityComponent<PlanetGrazer> Grazer { get; init; }

    public EntityComponent<PlanetSurface> Surface { get; init; }

    public ArrayFixed<int> Counts { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }

    public float FractionOfOxygen { get; init; }

    public int Day { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        var places = table.GetSpan(Place);
        var grazers = table.GetSpan(Grazer);
        ref readonly var surface = ref table.GetSingleton(Surface);
        ReadOnlySpan<float> heights = surface.Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = surface.SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<int> foodOfEach = FoodOfEach.AsSpan();
        for (var row = start; row < end; row++)
        {
            ref var grazer = ref grazers[row];
            ref var place = ref places[row];
            var cell = place.Cell;
            var food = foodOfEach[cell];
            grazer.Gained = food - PlanetGrazers.GetBreathed(grazer.Carbon);
            grazer.Carbon += grazer.Gained;
            grazer.Days++;
            var temperature = PlanetClimate.GetTemperature(seaLevelTemperatures[cell], heights[cell]);
            grazer.Fate = PlanetGrazers.GetFate(grazer, temperature, FractionOfOxygen);
            if (grazer.Fate != PlanetFate.Dies)
            {
                MoveTowardFood(surface, ref place, grazer.Seed, food);
            }
        }
    }

    private void MoveTowardFood(
        in PlanetSurface surface,
        ref PlanetPlace place,
        uint seed,
        int food)
    {
        var random = PlanetNoise.Mix(seed ^ (uint)Day);
        if (PlanetNoise.GetFraction(random) >= PlanetGrazers.ChanceToMove)
        {
            return;
        }

        ref readonly var neighbors = ref surface.Neighbors.AsSpan()[place.Cell];
        var best = place.Cell;
        var mostFood = food * PlanetGrazers.MoreFoodToMove;
        FindMoreFood(surface, neighbors.Left, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Right, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Below, ref best, ref mostFood);
        FindMoreFood(surface, neighbors.Above, ref best, ref mostFood);
        if (best != place.Cell)
        {
            place.Cell = best;
            place.Direction = PlanetGrazers.GetDirectionInCell(best, random);
        }
    }

    private void FindMoreFood(
        in PlanetSurface surface,
        int cell,
        ref int best,
        ref float mostFood)
    {
        if (surface.Heights[cell] == 0)
        {
            return;
        }

        var food = PlanetGrazers.GetFoodOfEach(surface.Plants[cell], Counts[cell] + 1);
        if (food > mostFood)
        {
            best = cell;
            mostFood = food;
        }
    }
}
