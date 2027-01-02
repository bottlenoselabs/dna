// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal struct CrashingGame : IApp
{
    public const int LastFrame = 3;

    public static int Run()
    {
        var frameNumber = 0;
        while (App.BeginFrame(out var frame))
        {
            frameNumber++;
            if (frameNumber == LastFrame)
            {
                Checks.Fail("This game fails a check on purpose."u8);
            }

            var turn = new InputEvent
            {
                Type = InputEventType.MouseWheel,
                MouseWheel = new Vector2(0, 1)
            };
            Input.PushEvent(turn);
            frame.End();
        }

        return 0;
    }
}
