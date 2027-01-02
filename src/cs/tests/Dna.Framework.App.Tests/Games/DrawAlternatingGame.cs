// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct DrawAlternatingGame : IApp
{
    public static ProfilerBlock DrawJob { get; private set; }

    public static int Run()
    {
        Profiler.Start();
        var isInAJob = false;
        while (App.BeginFrame(out var frame))
        {
            isInAJob = !isInAJob;
            if (isInAJob)
            {
                frame.Draw(default(NothingDrawn));
            }
            else
            {
                frame.EndUpdate();
                frame.BeginDraw();
                frame.End();
            }
        }

        DrawJob = ProfilerBlocks.Find("Draw job"u8);
        Profiler.Stop();
        return 0;
    }
}
