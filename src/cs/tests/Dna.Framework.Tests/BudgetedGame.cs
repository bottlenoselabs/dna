// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct BudgetedGame : IGame
{
    public static float FrameTimeBudgetSeconds { get; private set; }

    public static float GivenBudgetShare { get; private set; }

    public static int Run()
    {
        FrameTimeBudgetSeconds = 0;
        GivenBudgetShare = 0;
        Profiler.Start();
        while (Game.BeginFrame(out var frame))
        {
            Profiler.Begin("Step"u8, budgetShare: 0.25f);
            Profiler.End();
            var blocks = Profiler.Blocks;
            if (!blocks.IsEmpty)
            {
                FrameTimeBudgetSeconds = blocks[0].BudgetSeconds;
                GivenBudgetShare = blocks[0].GivenBudgetShare;
            }

            frame.End();
        }

        return 0;
    }
}
