// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct FillingJob : IJob
{
    public Job* WaitsFor { get; init; }

    public Job* After { get; init; }

    public int* Counts { get; init; }

    public void Execute()
    {
        var countingJob = new CountingJob { Counts = Counts };
        unsafe
        {
            WaitsFor->Wait();
            for (var i = 0; i < Jobs.MaximumJobCount; i++)
            {
                _ = Jobs.Schedule(countingJob, *After);
            }
        }
    }
}
