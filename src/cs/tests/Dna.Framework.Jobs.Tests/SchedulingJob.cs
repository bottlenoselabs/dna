// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SchedulingJob : IJob
{
    public int* Counts { get; init; }

    public void Execute()
    {
        _ = Jobs.Schedule(new CountingJob { Counts = Counts });
    }
}
