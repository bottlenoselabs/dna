// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct WindowlessGame : IGame
{
    public const int Width = 32;
    public const int Height = 16;
    public const int FrameCount = 5;
    public const int ExitCode = 7;

    public static byte[] Pixels { get; } = new byte[Width * Height * 4];

    public static int DrawnCount { get; private set; }

    public static int ThreadId { get; private set; }

    public static bool HadWindow { get; private set; }

    public static long AllocatedBytes { get; private set; }

    public static int Run()
    {
        DrawnCount = 0;
        ThreadId = Environment.CurrentManagedThreadId;
        HadWindow = Game.Window.IsAlive;
        Game.IsRunningWhileHidden = true;
        GpuTexture lastRenderTarget = default;
        var allocatedBefore = 0L;
        while (DrawnCount < FrameCount && Game.BeginFrame(out var frame))
        {
            if (frame.TryGetRenderTarget(out lastRenderTarget))
            {
                DrawnCount++;
                var renderPass = new GpuRenderPass
                {
                    ColorTarget = lastRenderTarget,
                    ClearColor = new Vector4(0, 0, DrawnCount == FrameCount ? 1 : 0, 1)
                };
                frame.Commands.BeginRenderPass(renderPass);
                frame.Commands.EndRenderPass();
            }

            frame.End();
            if (DrawnCount == 2)
            {
                allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
            }
        }

        AllocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        GpuDevice.WaitIdle();
        lastRenderTarget.ReadPixels(Pixels);
        return ExitCode;
    }
}
