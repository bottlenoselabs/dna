// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SecondThoughtParallelSystem : IParallelSystem
{
    public void Run(in EntityBatch batch)
    {
        var entities = batch.GetEntities();
        var speeds = batch.Read<TestSpeed>();
        foreach (var row in batch)
        {
            var speed = speeds[row];
            _ = entities[row].Remove<TestSpeed>().Remove<TestSleeping>();
            if (speed.Value % 2 == 0)
            {
                speed.Value++;
                _ = entities[row].Set(speed).Add<TestSleeping>();
            }
        }
    }
}
