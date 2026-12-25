// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Benchmarks.Storage;

internal static partial class TrialCases
{
    private const int ItemsInALine = 8;

    private static void RunMany(int number)
    {
        const int pickCount = 200_000;
        switch (number)
        {
            case 28:
                BenchmarkRunner.Run(new TrialMany(2, 1, pickCount, isAdding: false), "read-2"u8, pickCount);
                break;
            case 29:
                BenchmarkRunner.Run(new TrialMany(32, 1, pickCount, isAdding: true), "add-32"u8, pickCount);
                break;
            case 30:
                BenchmarkRunner.Run(new TrialMany(32, 1, pickCount, isAdding: false), "read-32"u8, pickCount);
                break;
            case 31:
                BenchmarkRunner.Run(new TrialMany(512, 1, pickCount, isAdding: true), "add-512"u8, pickCount);
                break;
            case 32:
                BenchmarkRunner.Run(new TrialMany(512, 1, pickCount, isAdding: false), "read-512"u8, pickCount);
                break;
            case 33:
                BenchmarkRunner.Run(new TrialMany(32, 16, pickCount, isAdding: true), "add-32-of-512"u8, pickCount);
                break;
            case 34:
                BenchmarkRunner.Run(new TrialMany(32, 16, pickCount, isAdding: false), "read-32-of-512"u8, pickCount);
                break;
            case 35:
                BenchmarkRunner.Run(new TrialSteps(6, 10_000, 10, isDynamic: false, 0), "step-6"u8, 600_000);
                break;
            case 36:
                BenchmarkRunner.Run(new TrialSteps(12, 10_000, 10, isDynamic: false, 0), "step-12"u8, 1_200_000);
                break;
            case 37:
                BenchmarkRunner.Run(new TrialSteps(12, 300_000, 1, isDynamic: false, 0), "step-12-large"u8, 3_600_000);
                break;
            case 38:
                BenchmarkRunner.Run(new TrialSteps(6, 10_000, 10, isDynamic: true, 0), "step-dynamic-6"u8, 600_000);
                break;
            case 39:
                BenchmarkRunner.Run(new TrialSteps(12, 10_000, 10, isDynamic: true, 0), "step-dynamic-12"u8, 1_200_000);
                break;
            case 40:
                BenchmarkRunner.Run(new TrialColumns(10_000, 10), "columns-12"u8, 1_200_000);
                break;
            case 41:
                BenchmarkRunner.Run(new TrialCopying(1_000, 500, 0), "copy"u8, 1_000_000);
                break;
            case 42:
                BenchmarkRunner.Run(new TrialWide(30_000, pickCount, isDynamic: true), "wide"u8, pickCount);
                break;
            case 43:
                BenchmarkRunner.Run(new TrialWide(30_000, pickCount, isDynamic: false), "wide-bounded"u8, pickCount);
                break;
            case 44:
                BenchmarkRunner.Run(new TrialSteps(12, 10_000, 10, isDynamic: true, 4 * ItemsInALine), "step-dynamic-12-lines"u8, 1_200_000);
                break;
            case 45:
                BenchmarkRunner.Run(new TrialCopying(1_000, 500, ItemsInALine), "copy-near"u8, 1_000_000);
                break;
            case 46:
                TrialFollowing.Run("chain-16K"u8, 16 * 1024);
                break;
            case 47:
                TrialFollowing.Run("chain-256K"u8, 256 * 1024);
                break;
            case 48:
                TrialFollowing.Run("chain-8M"u8, 8 * MemoryOptions.Megabyte);
                break;
            case 49:
                TrialFollowing.Run("chain-128M"u8, 128 * MemoryOptions.Megabyte);
                break;
            default:
                break;
        }
    }
}
