// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct SummingJob : IJobBatch
{
    public long* Sum { get; init; }

    public void Execute(
        int start,
        int end)
    {
        unsafe
        {
            _ = Interlocked.Add(ref *Sum, end - start);
        }
    }
}
