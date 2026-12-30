// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct RecordingJob : IJob
{
    public int* Order { get; init; }

    public int* Count { get; init; }

    public int Number { get; init; }

    public void Execute()
    {
        unsafe
        {
            Order[Interlocked.Increment(ref *Count) - 1] = Number;
        }
    }
}
