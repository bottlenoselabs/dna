// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct GpuMeasuredGame : IGame
{
    public static long GpuBytes { get; private set; }

    public static int Run()
    {
        GpuBytes = 0;
        while (Game.BeginFrame(out var frame))
        {
            GpuBytes = Memory.GpuBudget.Allocated;
            frame.End();
        }

        return 0;
    }
}
