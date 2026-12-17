// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly unsafe struct CountingJob : IJob, IJobForEach
{
    public int* Counts { get; init; }

    public ulong* ThreadIds { get; init; }

    public void Execute()
    {
        _ = Interlocked.Increment(ref Counts[0]);
        if (ThreadIds != null)
        {
            ThreadIds[0] = Thread.CurrentId;
        }
    }

    public void Execute(
        int start,
        int end)
    {
        for (var index = start; index < end; index++)
        {
            _ = Interlocked.Increment(ref Counts[index]);
            if (ThreadIds != null)
            {
                ThreadIds[index] = Thread.CurrentId;
            }
        }
    }
}
