// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct WaitingEntityJob : IEntityJob
{
    public int WaitingRow { get; init; }

    public void Execute(
        in EntityTable table,
        int start,
        int end)
    {
        if (start == WaitingRow)
        {
            Jobs.Schedule(default(EmptyJob)).Wait();
        }

        var entities = table.GetEntities();
        for (var row = start; row < end; row++)
        {
            _ = entities[row].Add<TestSleeping>();
        }
    }
}
