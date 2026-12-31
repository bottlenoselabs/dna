// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct GatedJob : IJobBatch
{
    public int* Order { get; init; }

    public int* Count { get; init; }

    public int* IsStarted { get; init; }

    public int* IsOpen { get; init; }

    public void Execute(
        int start,
        int end)
    {
        unsafe
        {
            Volatile.Write(ref *IsStarted, 1);
            while (Volatile.Read(ref *IsOpen) == 0)
            {
                Thread.Sleep(1);
            }

            Order[Interlocked.Increment(ref *Count) - 1] = 0;
        }
    }
}
