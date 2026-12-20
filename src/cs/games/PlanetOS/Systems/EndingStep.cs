// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct EndingStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(1);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var moisture = table.GetSpan<Moisture>();
        ReadOnlySpan<NextMoisture> nextMoisture = table.GetSpan<NextMoisture>();
        var clouds = table.GetSpan<CloudCover>();
        ReadOnlySpan<NextCloudCover> nextClouds = table.GetSpan<NextCloudCover>();
        var temperatures = table.GetSpan<SeaLevelTemperature>();
        ReadOnlySpan<NextSeaLevelTemperature> nextTemperatures = table.GetSpan<NextSeaLevelTemperature>();
        for (var cell = start; cell < end; cell++)
        {
            moisture[cell].Value = nextMoisture[cell].Value;
            clouds[cell].Value = nextClouds[cell].Value;
            temperatures[cell].Value = nextTemperatures[cell].Value;
        }
    }
}
