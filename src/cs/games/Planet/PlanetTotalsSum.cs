// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetTotalsSum : IJobSum<PlanetTotals>
{
    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<float> Ice { get; init; }

    public ArrayFixed<float> Wetness { get; init; }

    public ArrayFixed<float> Cover { get; init; }

    public ArrayFixed<int> Carbon { get; init; }

    public void Sum(
        int start,
        int end,
        out PlanetTotals sum)
    {
        ReadOnlySpan<float> shares = Shares.AsSpan();
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<float> ice = Ice.AsSpan();
        ReadOnlySpan<float> wetness = Wetness.AsSpan();
        ReadOnlySpan<float> cover = Cover.AsSpan();
        ReadOnlySpan<int> carbon = Carbon.AsSpan();
        sum = default;
        for (var cell = start; cell < end; cell++)
        {
            var share = shares[cell];
            var height = heights[cell];
            sum.Temperature += share * PlanetClimate.GetTemperature(seaLevelTemperatures[cell], height);
            sum.Ice += share * ice[cell];
            sum.Rain += share * wetness[cell];
            if (height > 0)
            {
                sum.Land += share;
                sum.LandWithPlants += share * cover[cell];
            }

            sum.CarbonInPlants += carbon[cell];
        }
    }

    public void Add(
        ref PlanetTotals total,
        in PlanetTotals batchSum)
    {
        total.Temperature += batchSum.Temperature;
        total.Ice += batchSum.Ice;
        total.Rain += batchSum.Rain;
        total.Land += batchSum.Land;
        total.LandWithPlants += batchSum.LandWithPlants;
        total.CarbonInPlants += batchSum.CarbonInPlants;
    }
}
