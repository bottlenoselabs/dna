// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct MeetingJob : IJobBatch
{
    private static readonly TimeSpan TimeToWait = TimeSpan.FromSeconds(5);

    public int* ArrivedCount { get; init; }

    public ulong* ThreadIds { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var startTicks = Stopwatch.GetTimestamp();
        unsafe
        {
            ThreadIds[start] = Thread.CurrentId;
            _ = Interlocked.Increment(ref *ArrivedCount);
            while (Volatile.Read(ref *ArrivedCount) < 2 && Stopwatch.GetElapsedTime(startTicks) < TimeToWait)
            {
                Thread.Sleep(1);
            }
        }
    }
}
