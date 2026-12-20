// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GrazingStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(0.1);

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        var grazing = table.GetSpan<Grazing>();
        var carbon = table.GetSpan<PlantCarbon>();
        var cover = table.GetSpan<PlantCover>();
        for (var cell = start; cell < end; cell++)
        {
            ref var grazingOfCell = ref grazing[cell];
            var count = grazingOfCell.Count;
            if (count == 0)
            {
                grazingOfCell.FoodOfEach = 0;
                continue;
            }

            var food = Grazers.GetFoodOfEach(carbon[cell].Value, count);
            grazingOfCell.FoodOfEach = food;
            carbon[cell].Value -= food * count;
            cover[cell].Value = Plants.GetCover(carbon[cell].Value, ground[cell].Share);
        }
    }
}
