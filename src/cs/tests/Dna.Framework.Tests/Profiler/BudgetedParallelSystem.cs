// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BudgetedParallelSystem : IParallelSystem
{
    public static TimeSpan Budget => TimeSpan.FromSeconds(1);

    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        var positions = table.GetSpan<TestPosition>();
        for (var row = start; row < end; row++)
        {
            positions[row].X++;
        }
    }
}
