// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static partial class TrialCases
{
    private const int FirstMany = 29;

    public static void Run(int number)
    {
        switch (number)
        {
            case 0:
                TrialArrayPausing.Run("pause-add"u8, 1_000_000);
                break;
            case 1:
                BenchmarkRunner.Run(new TrialAdding(1, 1_000_000), "add-grow"u8, 1_000_000);
                break;
            case 2:
                BenchmarkRunner.Run(new TrialSmall(1_000, 1_000, 0), "small-room"u8, 1_000_000);
                break;
            case 3:
                BenchmarkRunner.Run(new TrialRefilling(1_000_000), "add-room"u8, 1_000_000);
                break;
            case 4:
                BenchmarkRunner.Run(new TrialSmall(1_000_000, 10, 0), "room-x10"u8, 10_000_000);
                break;
            case 5:
                BenchmarkRunner.Run(new TrialAdding(10_000, 16), "make-16"u8, 10_000);
                break;
            case 6:
                BenchmarkRunner.Run(new TrialSmall(1_000, 1_000, 1), "small-index"u8, 1_000_000);
                break;
            case 7:
                BenchmarkRunner.Run(new TrialSmall(1_000, 1_000, 2), "small-span"u8, 1_000_000);
                break;
            case 8:
                BenchmarkRunner.Run(new TrialLooking(1_000_000, 1), "look-1000000"u8, 1_000_000);
                break;
            case 9:
                BenchmarkRunner.Run(new TrialLooking(1_000_000, 10), "look-1000000x10"u8, 10_000_000);
                break;
            case 10:
                BenchmarkRunner.Run(new TrialGetting(10_000, 10), "get-10000"u8, 100_000);
                break;
            case 11:
                BenchmarkRunner.Run(new TrialGetting(100_000, 10), "get-100000x10"u8, 1_000_000);
                break;
            case 12:
                BenchmarkRunner.Run(new EntityMaking(100_000, isKind: true, isWarm: false), "e-make"u8, 100_000);
                break;
            case 13:
                BenchmarkRunner.Run(new EntityDestroying(100_000), "e-destroy"u8, 100_000);
                break;
            case 14:
                BenchmarkRunner.Run(new EntityReplacing(100_000, 10_000), "e-replace"u8, 10_000);
                break;
            case 15:
                BenchmarkRunner.Run(new EntityChanging(100_000), "e-tag"u8, 100_000);
                break;
            case 16:
                BenchmarkRunner.Run(new EntityLooping(100_000, 100), "e-loop"u8, 10_000_000);
                break;
            case 17:
                TrialEntityPausing.Run("pause-make"u8, 100_000);
                break;
            case >= FirstMany:
                RunMany(number);
                break;
            default:
                RunNew(number);
                break;
        }
    }

    static partial void RunNew(int number);
}
