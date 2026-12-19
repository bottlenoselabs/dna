// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GrazingStep : IJobBatch
{
    public ArrayFixed<int> Counts { get; init; }

    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<int> PlantCarbon { get; init; }

    public ArrayFixed<float> PlantCover { get; init; }

    public ArrayFixed<int> FoodOfEach { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ReadOnlySpan<int> counts = Counts.AsSpan();
        ReadOnlySpan<float> shares = Shares.AsSpan();
        var plants = PlantCarbon.AsSpan();
        var cover = PlantCover.AsSpan();
        var foodOfEach = FoodOfEach.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var count = counts[cell];
            if (count == 0)
            {
                foodOfEach[cell] = 0;
                continue;
            }

            var food = Grazers.GetFoodOfEach(plants[cell], count);
            foodOfEach[cell] = food;
            plants[cell] -= food * count;
            cover[cell] = Plants.GetCover(plants[cell], shares[cell]);
        }
    }
}
