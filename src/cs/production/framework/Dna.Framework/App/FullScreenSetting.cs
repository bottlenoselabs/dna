// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class FullScreenSetting
{
    private static StringSpan Path => "full-screen.txt"u8;

    public static void Read()
    {
        if (!App.IsSafeMode)
        {
            Display.IsFullScreen = KeptNumbers.Read(Path, 0) != 0;
        }

        ref var state = ref App.SharedState;
        state.IsFullScreenKept = Display.IsFullScreen;
        state.IsFullScreenRead = true;
    }

    public static void KeepIfChanged()
    {
        ref var state = ref App.SharedState;
        var isFullScreen = Display.IsFullScreen;
        if (!state.IsFullScreenRead || state.IsFullScreenKept == isFullScreen)
        {
            return;
        }

        state.IsFullScreenKept = isFullScreen;
        KeptNumbers.Write(Path, isFullScreen ? 1 : 0);
    }
}
