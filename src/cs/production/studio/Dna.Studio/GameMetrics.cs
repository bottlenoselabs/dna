// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct GameMetrics
{
    public const int MaximumFrameCount = 240;
    public const int MaximumBlockCount = 256;
    public const int MaximumJobCount = 64;
    public const int MaximumWorkerCount = 32;
    public const int MaximumBudgetCount = 32;
    public const int MaximumAllocatorCount = 64;
    public const int MaximumMemoryHistoryCount = 240;
    public const long PollTicks = TimeSpan.TicksPerSecond / 4;

    private const int MaximumLabelBytes = 128;

    public ArrayBounded<float> FrameMilliseconds;
    public ArrayBounded<float> MemoryMegabytes;
    public ArrayBounded<GameMetricsBlock> Blocks;
    public ArrayBounded<GameMetricsJob> Jobs;
    public ArrayBounded<GameMetricsWorker> Workers;
    public ArrayBounded<GameMetricsBudget> Budgets;
    public ArrayBounded<GameMetricsAllocator> Allocators;
    public StringBounded Label;
    public LocalTime NextRequestTime;
    public long TimedFrameCount;
    public float FrameBudgetMilliseconds;
    public long MemorySize;
    public long MemoryGivenBytes;
    public uint SelectedAllocator;
    public bool IsRecording;
    public bool IsMemoryStruggling;
    public bool IsOnlyOverBudget;
    public bool IsHidingShort;
    public bool IsWaiting;
    public bool IsReading;
    public bool HasData;

    public readonly bool IsAlive =>
        FrameMilliseconds.IsAlive
        && MemoryMegabytes.IsAlive
        && Blocks.IsAlive
        && Jobs.IsAlive
        && Workers.IsAlive
        && Budgets.IsAlive
        && Allocators.IsAlive
        && Label.IsAlive;

    public static GameMetrics Create()
    {
        return new GameMetrics
        {
            FrameMilliseconds = ArrayBounded.Create<float>(Memory.Allocator, MaximumFrameCount),
            MemoryMegabytes = ArrayBounded.Create<float>(Memory.Allocator, MaximumMemoryHistoryCount),
            Blocks = ArrayBounded.Create<GameMetricsBlock>(Memory.Allocator, MaximumBlockCount),
            Jobs = ArrayBounded.Create<GameMetricsJob>(Memory.Allocator, MaximumJobCount),
            Workers = ArrayBounded.Create<GameMetricsWorker>(Memory.Allocator, MaximumWorkerCount),
            Budgets = ArrayBounded.Create<GameMetricsBudget>(Memory.Allocator, MaximumBudgetCount),
            Allocators = ArrayBounded.Create<GameMetricsAllocator>(Memory.Allocator, MaximumAllocatorCount),
            Label = StringBounded.Create(Memory.Allocator, MaximumLabelBytes)
        };
    }

    public void Destroy()
    {
        Label.Destroy();
        Allocators.Destroy();
        Budgets.Destroy();
        Workers.Destroy();
        Jobs.Destroy();
        Blocks.Destroy();
        MemoryMegabytes.Destroy();
        FrameMilliseconds.Destroy();
        this = default;
    }
}
