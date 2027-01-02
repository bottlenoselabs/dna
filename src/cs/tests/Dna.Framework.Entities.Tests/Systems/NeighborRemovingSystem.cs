// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NeighborRemovingSystem : IParallelSystem
{
    public int RowsToNeighbor { get; init; }

    public void Run(in EntityBatch batch)
    {
        var entities = batch.GetEntities();
        foreach (var row in batch)
        {
            _ = entities[row].Set(new TestSpeed { Value = 2 });
            var neighbor = row + RowsToNeighbor;
            if (neighbor >= 0 && neighbor < entities.Length)
            {
                _ = entities[neighbor].Remove<TestSpeed>();
            }
        }
    }
}
