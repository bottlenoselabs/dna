// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class FullScreenSetting
{
    private static StringSpan Path => "full-screen.txt"u8;

    public static void Read()
    {
        if (!Files.IsSafeMode)
        {
            Display.IsFullScreen = KeptNumbers.Read(Path, 0) != 0;
        }

        ref var settings = ref Display.Settings;
        settings.IsFullScreenKept = Display.IsFullScreen;
        settings.IsFullScreenRead = true;
    }

    public static void KeepIfChanged()
    {
        ref var settings = ref Display.Settings;
        var isFullScreen = Display.IsFullScreen;
        if (!settings.IsFullScreenRead || settings.IsFullScreenKept == isFullScreen)
        {
            return;
        }

        settings.IsFullScreenKept = isFullScreen;
        KeptNumbers.Write(Path, isFullScreen ? 1 : 0);
    }
}
