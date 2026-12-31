// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedParallelSystem : IParallelSystem
{
    public static float BudgetShare => 1;

    public void Run(in EntityBatch batch)
    {
        var positions = batch.Write<TestPosition>();
        foreach (var row in batch)
        {
            positions.Get(row).X++;
        }
    }
}
