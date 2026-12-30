// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct CountingJob : IJob, IJobBatch
{
    public int* Counts { get; init; }

    public ulong* ThreadIds { get; init; }

    public void Execute()
    {
        Execute(0, 1);
    }

    public void Execute(
        int start,
        int end)
    {
        for (var index = start; index < end; index++)
        {
            unsafe
            {
                _ = Interlocked.Increment(ref Counts[index]);
                if (ThreadIds != null)
                {
                    ThreadIds[index] = Thread.CurrentId;
                }
            }
        }
    }
}
