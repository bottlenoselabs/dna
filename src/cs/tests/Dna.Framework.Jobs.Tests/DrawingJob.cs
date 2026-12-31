// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct DrawingJob : IJob
{
    public const int BatchCount = 20;

    public int* Counts { get; init; }

    public int* CountInDraw { get; init; }

    public void Execute()
    {
        _ = Jobs.ScheduleBatches(new CountingJob { Counts = Counts }, BatchCount, 1);
        Jobs.WaitForTheDrawsJobs();
        unsafe
        {
            *CountInDraw = Counts[BatchCount - 1];
        }
    }
}
