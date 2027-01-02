// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct FrameMemoryGame : IApp
{
    public const int FrameCount = 40;
    public const int ShownFrame = 1 + Profiler.FramesKeptAroundTheShown;
    public const int HeldFrame = 25;
    public const int LetGoFrame = 35;
    public const int FrameMemoryGpuBytes = 1024;

    public static List<int> LiveFrameCounts { get; } = [];

    public static List<long> GeneralBytes { get; } = [];

    public static List<long> LastFinishedFrames { get; } = [];

    public static bool IsProfiled { get; set; }

    public static int GpuArrayCount { get; private set; }

    public static int Run()
    {
        LiveFrameCounts.Clear();
        GeneralBytes.Clear();
        LastFinishedFrames.Clear();
        GpuArrayCount = 0;
        var arrays = new List<ArrayFrozen<long>>();
        Profiler.RecordForTimeHistory(IsProfiled);
        while (App.BeginFrame(out var frame))
        {
            LastFinishedFrames.Add(App.LastFinishedFrame);
            var array = frame.MemoryCpu.CreateArrayFrozen<long>(1000);
            arrays.Add(array);
            GeneralBytes.Add(Memory.GeneralBudget.Allocated);
            LiveFrameCounts.Add(arrays.Count(static made => made.IsAlive));
            if (IsProfiled)
            {
                HoldFrames(arrays.Count);
            }

            GpuArrayCount += frame.MemoryGpu.CreateArray<byte>(FrameMemoryGpuBytes).IsAlive ? 1 : 0;
            frame.End();
        }

        Profiler.HoldFrames(false);
        Profiler.RecordForTimeHistory(false);
        return 0;
    }
    private static void HoldFrames(int frameNumber)
    {
        if (frameNumber == ShownFrame + 1)
        {
            Profiler.SetShownFrame(ShownFrame);
        }

        if (frameNumber is HeldFrame or LetGoFrame)
        {
            Profiler.HoldFrames(frameNumber == HeldFrame);
        }
    }
}
