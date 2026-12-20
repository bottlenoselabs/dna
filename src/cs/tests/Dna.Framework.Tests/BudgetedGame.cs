// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct BudgetedGame : IGame
{
    public static float FrameTimeBudgetSeconds { get; private set; }

    public static float GivenBudgetSeconds { get; private set; }

    public static int Run()
    {
        FrameTimeBudgetSeconds = 0;
        GivenBudgetSeconds = 0;
        Profiler.Start();
        while (Game.BeginFrame(out var frame))
        {
            Profiler.Begin("Step"u8, TimeSpan.FromMilliseconds(1));
            Profiler.End();
            var blocks = Profiler.Blocks;
            if (!blocks.IsEmpty)
            {
                FrameTimeBudgetSeconds = blocks[0].BudgetSeconds;
                GivenBudgetSeconds = blocks[0].GivenBudgetSeconds;
            }

            frame.End();
        }

        return 0;
    }
}
