// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct WaitingJob : IJob
{
    public int* Counts { get; init; }

    public void Execute()
    {
        var counting = new CountingJob { Counts = Counts + 1 };
        var job = Jobs.ScheduleBatches(counting, 100, 10);
        job.Wait();
        unsafe
        {
            Counts[0] = job.IsDone ? 1 : -1;
        }
    }
}
