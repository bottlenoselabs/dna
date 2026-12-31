// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class PlantsStep
{
    public static void Run(in EntityBatch batch, bool isEvenStep)
    {
        var carbonDioxide = Air.GetPressure(batch.GetSingleton<Totals>().CarbonInAir);
        var coverThatCarbonDioxideAllows = Plants.GetCoverThatCarbonDioxideAllows(carbonDioxide);
        var ground = batch.Read<Ground>();
        var seaLevelTemperatures = batch.Read<SeaLevelTemperature>();
        var ice = batch.Read<Ice>();
        var wetness = batch.Read<Wetness>();
        var carbon = batch.Write<PlantCarbon>();
        var cover = batch.Write<PlantCover>();
        foreach (var cell in batch)
        {
            var height = ground[cell].Height;
            if (height == 0)
            {
                continue;
            }

            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell].Get(!isEvenStep), height);
            var canGrow = Plants.GetCoverThatCanGrow(temperature, wetness[cell].Value, ice[cell].Value) * coverThatCarbonDioxideAllows;
            var carbonWhenCovered = ground[cell].Share * Plants.CarbonOfAllThePlanetCovered;
            var now = carbon.Get(cell).Value;
            var target = canGrow * carbonWhenCovered;
            var change = target > now ? Plants.GrowthPerStep : Plants.DyingPerStep;
            var next = now + (int)((target - now) * change);
            carbon.Get(cell).Value = next;
            cover.Get(cell).Value = next / carbonWhenCovered;
        }
    }
}
