// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct EarlyCountingJob : IJobBatch
{
    public int* Counts { get; init; }

    public int CountCount { get; init; }

    public int* EarlyCount { get; init; }

    public void Execute(
        int start,
        int end)
    {
        for (var index = CountCount - 1; index >= 0; index--)
        {
            unsafe
            {
                if (Volatile.Read(ref Counts[index]) == 0)
                {
                    _ = Interlocked.Increment(ref *EarlyCount);
                }
            }
        }
    }
}
