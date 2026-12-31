// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct ChangingParallelSystem : IParallelSystem
{
    public void Run(in EntityBatch batch)
    {
        var entities = batch.GetEntities();
        var speeds = batch.Read<TestSpeed>();
        foreach (var row in batch)
        {
            var entity = entities[row];
            switch (speeds[row].Value % 3)
            {
                case 0:
                    entity.Destroy();
                    break;
                case 1:
                    _ = entity.Add<TestSleeping>();
                    break;
                default:
                    break;
            }
        }
    }
}
