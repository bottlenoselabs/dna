// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct TimedGame : IGame
{
    public static List<TimeSpan> ElapsedTimes { get; } = [];

    public static int Run()
    {
        ElapsedTimes.Clear();
        while (Game.BeginFrame(out var frame))
        {
            ElapsedTimes.Add(frame.ElapsedTime);
            frame.End();
        }

        return 0;
    }
}
