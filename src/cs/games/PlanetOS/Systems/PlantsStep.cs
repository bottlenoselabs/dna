// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct PlantsStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(1);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var carbonDioxide = Air.GetPressure(table.GetSingleton<Totals>().CarbonInAir);
        var coverThatCarbonDioxideAllows = Plants.GetCoverThatCarbonDioxideAllows(carbonDioxide);
        ReadOnlySpan<Ground> ground = table.GetSpan<Ground>();
        ReadOnlySpan<NextSeaLevelTemperature> seaLevelTemperatures = table.GetSpan<NextSeaLevelTemperature>();
        ReadOnlySpan<Ice> ice = table.GetSpan<Ice>();
        ReadOnlySpan<Wetness> wetness = table.GetSpan<Wetness>();
        var carbon = table.GetSpan<PlantCarbon>();
        var cover = table.GetSpan<PlantCover>();
        for (var cell = start; cell < end; cell++)
        {
            var height = ground[cell].Height;
            if (height == 0)
            {
                continue;
            }

            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell].Value, height);
            var canGrow = Plants.GetCoverThatCanGrow(temperature, wetness[cell].Value, ice[cell].Value) * coverThatCarbonDioxideAllows;
            var carbonWhenCovered = ground[cell].Share * Plants.CarbonOfAllThePlanetCovered;
            var now = carbon[cell].Value;
            var target = canGrow * carbonWhenCovered;
            var change = target > now ? Plants.GrowthPerStep : Plants.DyingPerStep;
            var next = now + (int)((target - now) * change);
            carbon[cell].Value = next;
            cover[cell].Value = next / carbonWhenCovered;
        }
    }
}
