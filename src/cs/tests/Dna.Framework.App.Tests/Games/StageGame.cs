// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct StageGame : IApp
{
    public const int LastFrame = 20;

    public static List<int> DoneCounts { get; } = [];

    public static int Run()
    {
        DoneCounts.Clear();
        StageJob.DoneCount = 0;
        var frameNumber = 0;
        while (App.BeginFrame(out var frame))
        {
            frameNumber++;
            _ = Jobs.ScheduleBatches(default(StageJob), StageJob.BatchCount, 1);
            if (frameNumber == LastFrame)
            {
                return 0;
            }

            if (frameNumber == 1)
            {
                frame.BeginDraw();
            }

            frame.EndUpdate();
            DoneCounts.Add(StageJob.DoneCount);
            frame.BeginDraw();
            if (frameNumber == 1)
            {
                frame.EndUpdate();
                frame.BeginDraw();
            }

            _ = Jobs.ScheduleBatches(default(StageJob), StageJob.BatchCount, 1);
            frame.End();
            DoneCounts.Add(StageJob.DoneCount);
        }

        return 0;
    }
}
