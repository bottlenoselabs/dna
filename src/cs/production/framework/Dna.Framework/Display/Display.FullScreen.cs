// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static bool IsFullScreenToChange => !App.IsReplaying && Window.IsAlive && Window.IsFullScreenToChange;

    internal static void WakeToChange()
    {
        if (!Volatile.Read(ref Copied.IsCopied) && !IsFullScreenToChange)
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            Win32.WakeWindowThread();
        }
        else if (TargetPlatform.IsMacOS)
        {
            AppKit.WakeMainThread();
        }
    }

    internal static void RefuseFullScreen()
    {
        if (!TargetPlatform.IsMacOS)
        {
            return;
        }

        foreach (var entry in Windows)
        {
            AppKit.RefuseFullScreen(entry.Value.Window);
        }
    }

    internal static void ChangeFullScreen()
    {
        if (!IsFullScreenToChange)
        {
            return;
        }

        var isFullScreen = App.IsFullScreen;
        foreach (var entry in Windows)
        {
            if (entry.Value.IsFullScreen == isFullScreen)
            {
                continue;
            }

            if (TargetPlatform.IsWindows)
            {
                Win32.SetFullScreen(ref entry.Value, isFullScreen);
            }
            else if (TargetPlatform.IsMacOS)
            {
                AppKit.ToggleFullScreen(ref entry.Value);
            }
        }
    }
}
