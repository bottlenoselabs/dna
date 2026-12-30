// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct GraphJob : IJobBatch
{
    public Job* Jobs { get; init; }

    public int* DoneCounts { get; init; }

    public int* BatchCounts { get; init; }

    public int* WrongCount { get; init; }

    public int Number { get; init; }

    public int WaitsFor { get; init; }

    public int After { get; init; }

    public void Execute(
        int start,
        int end)
    {
        var numbers = Memory.LocalStack.CreateArrayBounded<int>(100);
        _ = numbers.Add(Number);
        unsafe
        {
            Jobs[WaitsFor].Wait();
            var isRight = numbers[0] == Number && IsDone(WaitsFor) && IsDone(After);
            _ = Interlocked.Add(ref *WrongCount, isRight ? 0 : 1);
            numbers.Destroy();
            _ = Interlocked.Increment(ref DoneCounts[Number]);
        }
    }

    private bool IsDone(int number)
    {
        unsafe
        {
            return Volatile.Read(ref DoneCounts[number]) == BatchCounts[number];
        }
    }
}
