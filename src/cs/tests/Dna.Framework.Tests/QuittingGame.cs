// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct QuittingGame : IApp
{
    public const int LastFrame = 5;

    public static Action<int> Play { get; set; } = static _ => { };

    public static int FrameCount { get; private set; }

    public static int Run()
    {
        FrameCount = 0;
        while (FrameCount < LastFrame && App.BeginFrame(out var frame))
        {
            FrameCount++;
            Play(FrameCount);
            frame.End();
        }

        return 0;
    }
}
