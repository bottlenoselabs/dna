// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal readonly struct DrawingTest : IDrawJob
{
    private static long _updatedFrame;

    public static List<long> DrawnFrames { get; } = [];

    public static List<int> JobCounts { get; } = [];

    public static List<bool> WereBeside { get; } = [];

    public static GpuTexture LastTarget { get; private set; }

    public static DrawFrame LastFrame { get; private set; }

    public static long UpdatedFrame
    {
        get => Volatile.Read(ref _updatedFrame);
        set => Volatile.Write(ref _updatedFrame, value);
    }

    public long Number { get; init; }

    public long WaitsForUpdate { get; init; }

    public Matrix4x4 First { get; init; }

    public Matrix4x4 Second { get; init; }

    public Matrix4x4 Third { get; init; }

    public Matrix4x4 Fourth { get; init; }

    public ArrayFrozen<Color> ClearColor { get; init; }

    public static void Reset()
    {
        DrawnFrames.Clear();
        JobCounts.Clear();
        WereBeside.Clear();
        StageJob.DoneCount = 0;
        UpdatedFrame = 0;
    }

    public void Draw(in DrawFrame frame)
    {
        JobCounts.Add(StageJob.DoneCount);
        var waitsForUpdate = WaitsForUpdate;
        WereBeside.Add(SpinWait.SpinUntil(() => UpdatedFrame >= waitsForUpdate, TimeSpan.FromSeconds(10)));
        System.Threading.Thread.Sleep(1);
        GpuDevice.WaitIdle();
        var isDrawn = frame.TryGetRenderTarget(out var renderTarget) && frame.MemoryCpu.CreateArrayFrozen<int>(1).IsAlive && frame.MemoryGpu.CreateArray<int>(1).IsAlive;
        var renderPass = new GpuRenderPass
        {
            ColorTarget = renderTarget,
            ClearColor = ClearColor[0]
        };
        frame.Commands.BeginRenderPass(renderPass);
        frame.Commands.EndRenderPass();
        _ = Jobs.ScheduleBatches(default(StageJob), StageJob.BatchCount, 1);
        LastTarget = renderTarget;
        LastFrame = frame;
        DrawnFrames.Add(isDrawn ? Number : -1);
    }
}
