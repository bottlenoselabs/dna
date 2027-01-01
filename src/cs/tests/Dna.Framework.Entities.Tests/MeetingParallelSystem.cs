// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[NotState]
internal readonly struct MeetingParallelSystem : IParallelSystem
{
    public const int BatchCount = 2;

    private const long MillisecondsToWait = 5000;

    public int* ArrivedCount { get; init; }

    public ulong* ThreadIds { get; init; }

    public bool LeavesItsArray { get; init; }

    public void Run(in EntityBatch batch)
    {
        unsafe
        {
            ThreadIds[batch.Start == 0 ? 0 : 1] = Thread.CurrentId;
        }

        var positions = batch.Write<TestPosition>();
        var items = Memory.LocalStack.CreateArrayBounded<int>(batch.Count);
        MeetTheOther();
        foreach (var row in batch)
        {
            _ = items.Add(row);
        }

        MeetTheOther();
        foreach (var row in batch)
        {
            positions.Get(row).X = items[row - batch.Start];
        }

        if (!LeavesItsArray)
        {
            items.Destroy();
        }
    }

    private void MeetTheOther()
    {
        unsafe
        {
            var arrived = Interlocked.Increment(ref *ArrivedCount);
            var awaited = (arrived + 1) / BatchCount * BatchCount;
            var giveUpAt = Environment.TickCount64 + MillisecondsToWait;
            while (Volatile.Read(ref *ArrivedCount) < awaited && Environment.TickCount64 < giveUpAt)
            {
                Thread.Sleep(1);
            }
        }
    }
}
