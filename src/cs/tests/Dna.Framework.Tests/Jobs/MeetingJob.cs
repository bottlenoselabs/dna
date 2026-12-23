// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly unsafe struct MeetingJob : IJobBatch
{
    private const long MillisecondsToWait = 5000;

    public int* ArrivedCount { get; init; }

    public ulong* ThreadIds { get; init; }

    public void Execute(
        int start,
        int end)
    {
        ThreadIds[start] = Thread.CurrentId;
        _ = Interlocked.Increment(ref *ArrivedCount);
        var giveUpAt = Environment.TickCount64 + MillisecondsToWait;
        while (Volatile.Read(ref *ArrivedCount) < 2 && Environment.TickCount64 < giveUpAt)
        {
            System.Threading.Thread.Sleep(1);
        }
    }
}
