// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    public static unsafe void Wait(
        int* address,
        int value)
    {
        if (TargetPlatform.IsWindows)
        {
            WaitOnWindows(address, value);
            return;
        }

        if (TargetPlatform.IsMacOS)
        {
            WaitOnMacOS(address, value);
            return;
        }

        if (TargetPlatform.IsLinux)
        {
            WaitOnLinux(address, value);
        }
    }

    public static unsafe void Wake(
        int* address,
        int count)
    {
        if (TargetPlatform.IsWindows)
        {
            WakeOnWindows(address, count);
            return;
        }

        if (TargetPlatform.IsMacOS)
        {
            WakeOnMacOS(address, count);
            return;
        }

        if (TargetPlatform.IsLinux)
        {
            WakeOnLinux(address, count);
        }
    }

    public static unsafe void WakeAll(int* address)
    {
        if (TargetPlatform.IsWindows)
        {
            WakeAllOnWindows(address);
            return;
        }

        if (TargetPlatform.IsMacOS)
        {
            WakeAllOnMacOS(address);
            return;
        }

        if (TargetPlatform.IsLinux)
        {
            WakeOnLinux(address, int.MaxValue);
        }
    }
}
