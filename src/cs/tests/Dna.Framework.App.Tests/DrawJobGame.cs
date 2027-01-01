// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct DrawJobGame : IApp
{
    public const int FrameCount = 8;
    public const int Width = 32;
    public const int Height = 16;

    public static byte[] Pixels { get; } = new byte[Width * Height * 4];

    public static List<int> DrawnCounts { get; } = [];

    public static List<ProfilerStageTime> UpdateTimes { get; } = [];

    public static List<ProfilerStageTime> DrawTimes { get; } = [];

    public static int DrawnCountAfterTheLastFrame { get; private set; }

    public static int Run()
    {
        DrawingTest.Reset();
        DrawnCounts.Clear();
        UpdateTimes.Clear();
        DrawTimes.Clear();
        Profiler.RecordForTimeHistory(true);
        var number = 0L;
        while (App.BeginFrame(out var frame))
        {
            number++;
            DrawingTest.UpdatedFrame = number;
            var clearColor = frame.MemoryCpu.CreateArrayFrozen<Color>(1);
            clearColor[0] = new Color(0, 0, (byte)number);
            var drawing = new DrawingTest
            {
                Number = number,
                WaitsForUpdate = Jobs.WorkerThreadCount > 0 && number < FrameCount ? number + 1 : 0,
                ClearColor = clearColor
            };

            frame.Draw(drawing);

            if (Jobs.WorkerThreadCount == 0)
            {
                DrawnCounts.Add(DrawingTest.DrawnFrames.Count);
            }

            if (number > 1)
            {
                UpdateTimes.Add(Profiler.GetStageTime(number - 1, ProfilerStage.Update));
                DrawTimes.Add(Profiler.GetStageTime(number - 1, ProfilerStage.Draw));
            }
        }

        DrawnCountAfterTheLastFrame = DrawingTest.DrawnFrames.Count;
        Profiler.RecordForTimeHistory(false);
        GpuDevice.WaitIdle();
        DrawingTest.LastTarget.ReadPixels(Pixels);
        return 0;
    }
}
