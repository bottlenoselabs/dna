// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct GrazingStep : IParallelSystem
{
    public static float BudgetShare => 0.005f;

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(in EntityBatch batch)
    {
        var ground = batch.Read<Ground>();
        var grazing = batch.Write<Grazing>();
        var carbon = batch.Write<PlantCarbon>();
        var cover = batch.Write<PlantCover>();
        foreach (var cell in batch)
        {
            ref var grazingOfCell = ref grazing.Get(cell);
            var count = grazingOfCell.Count;
            if (count == 0)
            {
                grazingOfCell.FoodOfEach = 0;
                continue;
            }

            var food = Grazers.GetFoodOfEach(carbon.Get(cell).Value, count);
            grazingOfCell.FoodOfEach = food;
            carbon.Get(cell).Value -= food * count;
            cover.Get(cell).Value = Plants.GetCover(carbon.Get(cell).Value, ground[cell].Share);
        }
    }
}
