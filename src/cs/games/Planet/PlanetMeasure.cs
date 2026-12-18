// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal readonly struct PlanetMeasure : IJobResult<PlanetTotals>
{
    public ArrayFixed<float> Shares { get; init; }

    public ArrayFixed<float> Heights { get; init; }

    public ArrayFixed<float> SeaLevelTemperatures { get; init; }

    public ArrayFixed<float> Ice { get; init; }

    public ArrayFixed<float> Wetness { get; init; }

    public ArrayFixed<float> Cover { get; init; }

    public ArrayFixed<int> Carbon { get; init; }

    public ArrayFixed<float> Moisture { get; init; }

    public ArrayFixed<float> Clouds { get; init; }

    public float FractionLetThroughByCarbonDioxide { get; init; }

    public void Execute(
        int start,
        int end,
        out PlanetTotals totals)
    {
        ReadOnlySpan<float> shares = Shares.AsSpan();
        ReadOnlySpan<float> heights = Heights.AsSpan();
        ReadOnlySpan<float> seaLevelTemperatures = SeaLevelTemperatures.AsSpan();
        ReadOnlySpan<float> ice = Ice.AsSpan();
        ReadOnlySpan<float> wetness = Wetness.AsSpan();
        ReadOnlySpan<float> cover = Cover.AsSpan();
        ReadOnlySpan<int> carbon = Carbon.AsSpan();
        ReadOnlySpan<float> moisture = Moisture.AsSpan();
        ReadOnlySpan<float> clouds = Clouds.AsSpan();
        var fractionLetThroughByCarbonDioxide = FractionLetThroughByCarbonDioxide;
        totals = default;
        for (var cell = start; cell < end; cell++)
        {
            var share = shares[cell];
            var height = heights[cell];
            totals.Temperature += share * PlanetClimate.GetTemperature(seaLevelTemperatures[cell], height);
            totals.Ice += share * ice[cell];
            totals.Rain += share * wetness[cell];
            totals.WholeLayers += share * PlanetLayers.GetWholeLayers(PlanetLayers.GetFractionAbsorbed(fractionLetThroughByCarbonDioxide, moisture[cell], clouds[cell]));
            totals.Clouds += share * clouds[cell];
            if (height > 0)
            {
                totals.Land += share;
                totals.LandWithPlants += share * cover[cell];
            }

            totals.CarbonInPlants += carbon[cell];
        }
    }

    public void Merge(
        ref PlanetTotals totals,
        in PlanetTotals batchTotals)
    {
        totals.Temperature += batchTotals.Temperature;
        totals.Ice += batchTotals.Ice;
        totals.Rain += batchTotals.Rain;
        totals.Land += batchTotals.Land;
        totals.LandWithPlants += batchTotals.LandWithPlants;
        totals.WholeLayers += batchTotals.WholeLayers;
        totals.Clouds += batchTotals.Clouds;
        totals.CarbonInPlants += batchTotals.CarbonInPlants;
    }
}
