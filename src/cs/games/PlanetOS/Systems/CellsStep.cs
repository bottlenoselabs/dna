// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct CellsStep : IParallelSystem
{
    public static float BudgetShare => 0.53f;

    public void Run(in EntityBatch batch)
    {
        ref readonly var climate = ref batch.GetSingleton<Climate>();
        var isEvenStep = climate.IsEvenStep;
        ClimateStep.Run(batch, climate);
        AirStep.Run(batch, isEvenStep);
        PlantsStep.Run(batch, isEvenStep);
    }
}
