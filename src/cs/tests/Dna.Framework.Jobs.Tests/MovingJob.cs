// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct MovingJob : IJobBatch
{
    private const int NumberCount = 1_000;

    public int* MoveCount { get; init; }

    public int* WrongCount { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var numbers = Memory.LocalStack.CreateArrayBounded<int>(NumberCount);
        for (var i = 0; i < NumberCount; i++)
        {
            _ = numbers.Add(start + i);
        }

        Jobs.BatchData = start + 1;
        var threadId = Thread.CurrentId;
        var spinningJob = new SpinningJob { SpinTime = TimeSpan.FromMicroseconds(20) };
        Jobs.ScheduleBatches(spinningJob, 4, 1).Wait();

        var isRight = Jobs.BatchData == start + 1;
        for (var i = 0; i < NumberCount; i++)
        {
            isRight &= numbers[i] == start + i;
        }

        Jobs.BatchData = 0;
        var later = Memory.LocalStack.CreateArrayBounded<int>(NumberCount);
        isRight &= later.IsAlive;
        later.Destroy();
        numbers.Destroy();
        unsafe
        {
            _ = Interlocked.Add(ref *MoveCount, threadId == Thread.CurrentId ? 0 : 1);
            _ = Interlocked.Add(ref *WrongCount, isRight ? 0 : 1);
        }
    }
}
