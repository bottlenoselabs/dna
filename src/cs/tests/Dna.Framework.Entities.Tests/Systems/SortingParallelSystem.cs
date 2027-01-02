// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SortingParallelSystem : IParallelSystem
{
    public void Run(in EntityBatch batch)
    {
        var speeds = batch.Read<TestSpeed>();
        var positions = batch.Write<TestPosition>();
        var slow = Memory.LocalStack.CreateArrayBounded<EntityRow>(batch.Count);
        foreach (var row in batch)
        {
            if (speeds[row].Value < 4)
            {
                _ = slow.Add(row);
            }
        }

        var fast = Memory.LocalStack.CreateArrayBounded<EntityRow>(batch.Count);
        foreach (var row in batch)
        {
            if (speeds[row].Value >= 4)
            {
                _ = fast.Add(row);
            }
        }

        foreach (var row in slow)
        {
            positions.Get(row).X = -speeds[row].Value;
        }

        foreach (var row in fast)
        {
            positions.Get(row).X = speeds[row].Value;
        }

        fast.Destroy();
        slow.Destroy();
    }
}
