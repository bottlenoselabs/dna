// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct BlockJob : IJob
{
    public int* Counts { get; init; }

    public void Execute()
    {
        Profiler.Begin("Before a wait"u8);
        Jobs.Schedule(new CountingJob { Counts = Counts }).Wait();
        Profiler.Begin("After a wait"u8);
        Profiler.End();
        Profiler.End();
    }
}
