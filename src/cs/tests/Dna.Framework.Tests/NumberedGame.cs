// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct NumberedGame : IApp
{
    public const int FrameCount = 8;
    public const int UnendedFrameCount = 3;

    public static List<long> MemoryNumbers { get; } = [];

    public static List<long> LastProfiledNumbers { get; } = [];

    public static int Run()
    {
        MemoryNumbers.Clear();
        LastProfiledNumbers.Clear();
        Profiler.RecordForTimeline(true);
        while (App.BeginFrame(out var frame))
        {
            MemoryNumbers.Add(Memory.FrameNumber);
            LastProfiledNumbers.Add(Profiler.NewestFrameNumber);
            var isUnended = MemoryNumbers.Count is 3 or 4 or 6;
            if (!isUnended)
            {
                frame.End();
            }
        }

        Profiler.RecordForTimeline(false);
        return 0;
    }
}
