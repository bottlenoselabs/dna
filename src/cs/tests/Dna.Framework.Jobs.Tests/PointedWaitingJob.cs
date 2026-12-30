// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct PointedWaitingJob : IJob
{
    public Job* WaitsFor { get; init; }

    public int* DoneCount { get; init; }

    public void Execute()
    {
        unsafe
        {
            WaitsFor->Wait();
            _ = Interlocked.Increment(ref *DoneCount);
        }
    }
}
