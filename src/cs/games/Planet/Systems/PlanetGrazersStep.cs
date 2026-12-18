// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetGrazersStep : IEntityJob
{
    public EntityComponent<PlanetPlace> Place { get; init; }

    public EntityComponent<PlanetGrazer> Grazer { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<PlanetNeighbors> Neighbors { get; init; }

    public ArrayFixed<int> Counts { get; init; }

    public ArrayFixed<int> Plants { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public float FractionOfOxygen { get; init; }

    public int Day { get; init; }

    public void Execute(
        in EntityChunk chunk,
        int start,
        int end)
    {
        var places = chunk.GetSpan(Place);
        var grazers = chunk.GetSpan(Grazer);
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<int> foodOfEach = FoodOfEach.AsSpan();
        for (var row = start; row < end; row++)
        {
            ref var grazer = ref grazers[row];
            ref var place = ref places[row];
            var cell = place.Cell;
            var food = foodOfEach[cell];
            grazer.Carbon += food - PlanetGrazers.GetBreathed(grazer.Carbon);
            grazer.Days++;
            var temperature = PlanetClimate.GetTemperature(seaLevelTemperatures[cell], heights[cell]);
            grazer.Fate = PlanetGrazers.GetFate(grazer, temperature, FractionOfOxygen);
            if (grazer.Fate != PlanetFate.Dies)
            {
                MoveTowardFood(ref place, grazer.Seed, food);
            }
        }
    }

    private void MoveTowardFood(
        ref PlanetPlace place,
        uint seed,
        int food)
    {
        var random = PlanetNoise.Mix(seed ^ (uint)Day);
        if (PlanetNoise.GetFraction(random) >= PlanetGrazers.ChanceToMove)
        {
            return;
        }

        ref readonly var neighbors = ref Neighbors.AsSpan()[place.Cell];
        var best = place.Cell;
        var mostFood = food * PlanetGrazers.MoreFoodToMove;
        FindMoreFood(neighbors.Left, ref best, ref mostFood);
        FindMoreFood(neighbors.Right, ref best, ref mostFood);
        FindMoreFood(neighbors.Below, ref best, ref mostFood);
        FindMoreFood(neighbors.Above, ref best, ref mostFood);
        if (best != place.Cell)
        {
            place.Cell = best;
            place.Direction = PlanetGrazers.GetDirectionInCell(best, random);
        }
    }

    private void FindMoreFood(
        int cell,
        ref int best,
        ref float mostFood)
    {
        if (Heights[cell] == 0)
        {
            return;
        }

        var food = PlanetGrazers.GetFoodOfEach(Plants[cell], Counts[cell] + 1);
        if (food > mostFood)
        {
            best = cell;
            mostFood = food;
        }
    }
}
