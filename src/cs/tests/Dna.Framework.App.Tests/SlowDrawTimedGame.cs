// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct SlowDrawTimedGame : IApp
{
    public static double StageSeconds { get; private set; }

    public static double JobSeconds { get; private set; }

    public static int Run()
    {
        var number = 0L;
        var stageTicks = 0L;
        Profiler.RecordForTimeHistory(true);
        while (App.BeginFrame(out var frame))
        {
            number++;
            frame.Draw(default(SlowDrawing));
            if (number > 1)
            {
                var time = Profiler.GetStageTime(number - 1, ProfilerStage.Draw);
                stageTicks += time.EndTicks - time.StartTicks;
            }
        }

        var drawJob = ProfilerBlocks.Find("Draw job"u8);
        StageSeconds = stageTicks / (double)Stopwatch.Frequency;
        JobSeconds = drawJob.SecondsPerFrame * (double)drawJob.RanFrameCount;
        Profiler.RecordForTimeHistory(false);
        return 0;
    }
}
