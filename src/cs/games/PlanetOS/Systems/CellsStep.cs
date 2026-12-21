// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct CellsStep : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromMilliseconds(8.9);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ref readonly var climate = ref table.GetSingleton<Climate>();
        var isEvenStep = climate.IsEvenStep;
        ClimateStep.Run(
            table,
            start,
            end,
            climate);
        AirStep.Run(
            table,
            start,
            end,
            isEvenStep);
        PlantsStep.Run(
            table,
            start,
            end,
            isEvenStep);
    }
}
