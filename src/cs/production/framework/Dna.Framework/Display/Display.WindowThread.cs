// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    private static bool _isWindowToShow;

    internal static void AskToShowWindow()
    {
        Volatile.Write(ref _isWindowToShow, true);
    }

    internal static void WakeToChange()
    {
        if (!Volatile.Read(ref Copied.IsCopied) &&
            !IsFullScreenToChange &&
            !IsMouseToChange &&
            !Volatile.Read(ref _isWindowToShow))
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

    internal static void MakeChanges()
    {
        WriteCopied();
        ChangeFullScreen();
        KeepMouse();
        ShowWindow();
    }

    private static void ShowWindow()
    {
        if (!Volatile.Read(ref _isWindowToShow))
        {
            return;
        }

        Volatile.Write(ref _isWindowToShow, false);
        foreach (var entry in Windows)
        {
            if (TargetPlatform.IsWindows)
            {
                Win32.ShowWindow(entry.Value.Window);
            }
            else if (TargetPlatform.IsMacOS)
            {
                AppKit.ShowWindow(entry.Value.Window);
            }
        }
    }
}
