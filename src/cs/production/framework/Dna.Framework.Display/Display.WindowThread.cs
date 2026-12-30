// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Display
{
    internal static void WakeToChange()
    {
        if (!Volatile.Read(ref Copied.IsCopied) && !IsFullScreenToChange && !IsMouseToChange)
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
    }
}
