// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct NestingJob : IJob
{
    public TimeSpan SpinTime { get; init; }

    public int BatchCount { get; init; }

    public void Execute()
    {
        var spinningJob = new SpinningJob { SpinTime = SpinTime };
        Jobs.ScheduleBatches(spinningJob, BatchCount, 1).Wait();
    }
}
