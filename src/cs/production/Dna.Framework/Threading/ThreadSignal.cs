// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    public static unsafe void Wait(
        int* address,
        int value)
    {
        if (TargetSystem.IsWindows)
        {
            WaitOnWindows(address, value);
            return;
        }

        if (TargetSystem.IsMacOS)
        {
            WaitOnMacOS(address, value);
            return;
        }

        WaitOnLinux(address, value);
    }

    public static unsafe void Wake(
        int* address,
        int count)
    {
        if (TargetSystem.IsWindows)
        {
            WakeOnWindows(address, count);
            return;
        }

        if (TargetSystem.IsMacOS)
        {
            WakeOnMacOS(address, count);
            return;
        }

        WakeOnLinux(address, count);
    }

    public static unsafe void WakeAll(int* address)
    {
        if (TargetSystem.IsWindows)
        {
            WakeAllOnWindows(address);
            return;
        }

        if (TargetSystem.IsMacOS)
        {
            WakeAllOnMacOS(address);
            return;
        }

        WakeOnLinux(address, int.MaxValue);
    }
}
