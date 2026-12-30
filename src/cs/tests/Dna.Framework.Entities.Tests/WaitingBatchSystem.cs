// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct WaitingBatchSystem : ISystem
{
    public int WaitingRow { get; init; }

    public void Run(World world)
    {
        var waitingJob = new WaitingEntityJob { WaitingRow = WaitingRow };
        world.Schedule(waitingJob, world.Query<TestSpeed>(), 1).Wait();
    }

    public void Destroy()
    {
    }
}
