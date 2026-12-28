// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SortingParallelSystem : IParallelSystem
{
    public void Run(
        in EntityTable table,
        int start,
        int end)
    {
        ReadOnlySpan<TestSpeed> speeds = table.GetSpan<TestSpeed>()[start..end];
        var positions = table.GetSpan<TestPosition>()[start..end];
        var slow = Memory.LocalStack.CreateArrayBounded<int>(speeds.Length);
        for (var row = 0; row < speeds.Length; row++)
        {
            if (speeds[row].Value < 4)
            {
                _ = slow.Add(row);
            }
        }

        var fast = Memory.LocalStack.CreateArrayBounded<int>(speeds.Length);
        for (var row = 0; row < speeds.Length; row++)
        {
            if (speeds[row].Value >= 4)
            {
                _ = fast.Add(row);
            }
        }

        foreach (var row in slow)
        {
            positions[row].X = -speeds[row].Value;
        }

        foreach (var row in fast)
        {
            positions[row].X = speeds[row].Value;
        }

        fast.Destroy();
        slow.Destroy();
    }
}
