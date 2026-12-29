// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct WaitingGame : IGame
{
    public const int FrameCount = 5;

    public static int RunCount { get; private set; }

    public static bool IsWaitingInAFrame { get; set; }

    public static int Run()
    {
        RunCount = 0;
        while (RunCount < FrameCount && Game.BeginFrame(out var frame))
        {
            RunCount++;
            if (IsWaitingInAFrame)
            {
                Game.WaitForInput(TimeSpan.MaxValue);
            }

            frame.End();
            Game.WaitForInput(TimeSpan.MaxValue);
        }

        return 0;
    }
}
