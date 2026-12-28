// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct HashedGame : IGame
{
    public static bool IsHashing { get; set; } = true;

    public static long DifferentFrame { get; set; }

    public static long DifferentWorldFrame { get; set; }

    public static long FrameCount { get; private set; }

    public static int Run()
    {
        FrameCount = 0;
        Span<int> scores = [1, 2, 3];
        var world = World.Create("Hashed"u8);
        world.Set(default(TestState));
        while (Game.BeginFrame(out var frame))
        {
            FrameCount++;
            scores[0] += (int)FrameCount;
            if (FrameCount == DifferentFrame)
            {
                scores[2]++;
            }

            if (FrameCount == DifferentWorldFrame)
            {
                world.Get<TestState>().Count++;
            }

            if (IsHashing)
            {
                frame.AddToStateHash(FrameCount);
                frame.AddToStateHash<int>(scores);
                frame.AddToStateHash(world);
            }

            frame.End();
        }

        world.Destroy();
        return 0;
    }
}
