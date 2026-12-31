// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct MovingSystem : IParallelSystem
{
    public int Extra { get; init; }

    public void Run(in EntityBatch batch)
    {
        var positions = batch.Write<TestPosition>();
        var speeds = batch.Read<TestSpeed>();
        foreach (var row in batch)
        {
            positions.Get(row).X += speeds[row].Value + Extra;
        }
    }
}
