// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct GpuTimedGame : IApp
{
    public const int FrameLimit = 10_000;

    public static long StartTicks { get; private set; }

    public static long EndTicks { get; private set; }

    public static int Run()
    {
        var firstKeptFrame = 1L;
        StartTicks = 0;
        EndTicks = 0;
        Profiler.RecordForTimeline(true);
        while (EndTicks == 0 && App.BeginFrame(out var frame))
        {
            _ = frame.TryGetRenderTarget(out var renderTarget);
            var renderPass = new GpuRenderPass { ColorTarget = renderTarget };
            frame.Commands.BeginRenderPass(renderPass);
            frame.Commands.EndRenderPass();
            frame.End();
            System.Threading.Thread.Sleep(1);
            for (var number = firstKeptFrame; number <= Profiler.NewestFrameNumber && EndTicks == 0; number++)
            {
                if (Profiler.TryGetGpuTime(number, out var startTicks, out var endTicks))
                {
                    StartTicks = startTicks;
                    EndTicks = endTicks;
                }
            }

            firstKeptFrame = Math.Max(1, Profiler.NewestFrameNumber - Profiler.KeptFrameCount);
        }

        Profiler.RecordForTimeline(false);
        return 0;
    }
}
