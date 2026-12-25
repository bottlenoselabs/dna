// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static partial class TrialCases
{
    static partial void RunNew(int number)
    {
        switch (number)
        {
            case 18:
                BenchmarkRunner.Run(new TrialNew(1_000, 1_000, 0), "adder-1000"u8, 1_000_000);
                break;
            case 19:
                BenchmarkRunner.Run(new TrialNew(1_000_000, 10, 0), "adder-1000000"u8, 10_000_000);
                break;
            case 20:
                BenchmarkRunner.Run(new TrialNew(1_000, 1_000, 1), "many-1000"u8, 1_000_000);
                break;
            case 21:
                BenchmarkRunner.Run(new TrialNew(1_000_000, 10, 1), "many-1000000"u8, 10_000_000);
                break;
            case 22:
                BenchmarkRunner.Run(new TrialNew(16, 10_000, 2), "shared-16"u8, 10_000);
                break;
            case 23:
                BenchmarkRunner.Run(new TrialNew(16, 10_000, 3), "shared-adder-16"u8, 10_000);
                break;
            case 24:
                BenchmarkRunner.Run(new TrialNewFar(1_000, 1_000, isReading: false), "far-room"u8, 1_000_000);
                break;
            case 25:
                BenchmarkRunner.Run(new TrialNewFar(1_000, 1_000, isReading: true), "far-index"u8, 1_000_000);
                break;
            case 26:
                RunOnAKeptStack(isReading: true, "living-look"u8);
                break;
            case 27:
                RunOnAKeptStack(isReading: false, "living-room"u8);
                break;
            case 28:
                BenchmarkRunner.Run(new TrialNewThread(16, 10_000), "thread-16"u8, 10_000);
                break;
            default:
                break;
        }
    }

    private static void RunOnAKeptStack(bool isReading, ReadOnlySpan<byte> name)
    {
        const int itemCount = 1_000_000;
        var stack = MemoryStack.Create(Memory.Allocator);
        BenchmarkRunner.Run(new TrialNewLiving(stack, itemCount, isReading), name, itemCount);
        stack.Destroy();
    }
}
