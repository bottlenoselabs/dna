// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct PlantsStep : IJobBatch
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(4);

    public float CoverThatCarbonDioxideAllows { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<float> Ice { get; init; }

    public ArrayFixed<float> Wetness { get; init; }

    public ArrayFixed<int> Carbon { get; init; }

    public ArrayFixed<float> Cover { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var coverThatCarbonDioxideAllows = CoverThatCarbonDioxideAllows;
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> shares = Shares.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<float> ice = Ice.AsSpan();
        ReadOnlySpan<float> wetness = Wetness.AsSpan();
        var carbon = Carbon.AsSpan();
        var cover = Cover.AsSpan();
        for (var cell = start; cell < end; cell++)
        {
            var height = heights[cell];
            if (height == 0)
            {
                continue;
            }

            var temperature = Climate.GetTemperature(seaLevelTemperatures[cell], height);
            var canGrow = Plants.GetCoverThatCanGrow(temperature, wetness[cell], ice[cell]) * coverThatCarbonDioxideAllows;
            var carbonWhenCovered = shares[cell] * Plants.CarbonOfAllThePlanetCovered;
            var now = carbon[cell];
            var target = canGrow * carbonWhenCovered;
            var change = target > now ? Plants.GrowthPerStep : Plants.DyingPerStep;
            var next = now + (int)((target - now) * change);
            carbon[cell] = next;
            cover[cell] = next / carbonWhenCovered;
        }
    }
}
