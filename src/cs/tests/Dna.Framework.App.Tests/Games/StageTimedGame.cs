// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct StageTimedGame : IApp
{
    public const int FrameCount = 8;
    public const int FrameWithoutADraw = 4;
    public const int UnendedFrame = 5;

    public static Dictionary<(long Frame, ProfilerStage Stage), ProfilerStageTime> Times { get; } = [];

    public static Dictionary<long, long> TicksAfterTheEnd { get; } = [];

    public static int Run()
    {
        Times.Clear();
        TicksAfterTheEnd.Clear();
        Profiler.RecordForTimeHistory(true);
        var number = 0L;
        while (App.BeginFrame(out var frame))
        {
            number++;
            Keep(number - 1);
            if (number == UnendedFrame)
            {
                continue;
            }

            if (number != FrameWithoutADraw)
            {
                frame.EndUpdate();
                frame.BeginDraw();
            }

            frame.End();
            TicksAfterTheEnd[number] = Stopwatch.GetTimestamp();
        }

        Profiler.RecordForTimeHistory(false);
        return 0;
    }

    private static void Keep(long number)
    {
        for (var stage = ProfilerStage.Input; stage < ProfilerStage.Gpu; stage++)
        {
            Times[(number, stage)] = Profiler.GetStageTime(number, stage);
        }
    }
}
