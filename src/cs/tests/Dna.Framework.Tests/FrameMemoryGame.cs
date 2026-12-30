// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct FrameMemoryGame : IApp
{
    public const int FrameCount = 6;
    public const int FrameMemoryGpuBytes = 1024;

    public static List<int> LiveFrameCounts { get; } = [];

    public static List<long> LastFinishedFrames { get; } = [];

    public static int GpuArrayCount { get; private set; }

    public static int Run()
    {
        LiveFrameCounts.Clear();
        LastFinishedFrames.Clear();
        GpuArrayCount = 0;
        var arrays = new List<ArrayFrozen<long>>();
        while (App.BeginFrame(out var frame))
        {
            LastFinishedFrames.Add(App.LastFinishedFrame);
            var array = frame.MemoryCpu.CreateArrayFrozen<long>(1000);
            arrays.Add(array);
            LiveFrameCounts.Add(arrays.Count(static made => made.IsAlive));
            GpuArrayCount += frame.MemoryGpu.CreateArray<byte>(FrameMemoryGpuBytes).IsAlive ? 1 : 0;
            frame.End();
        }

        return 0;
    }
}
