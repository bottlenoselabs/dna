// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    public static unsafe void Wait(
        int* address,
        int value)
    {
        if (OperatingSystem.IsWindows())
        {
            WaitOnWindows(address, value);
            return;
        }

        if (OperatingSystem.IsMacOS())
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
        if (OperatingSystem.IsWindows())
        {
            WakeOnWindows(address, count);
            return;
        }

        if (OperatingSystem.IsMacOS())
        {
            WakeOnMacOS(address, count);
            return;
        }

        WakeOnLinux(address, count);
    }

    public static unsafe void WakeAll(int* address)
    {
        if (OperatingSystem.IsWindows())
        {
            WakeAllOnWindows(address);
            return;
        }

        if (OperatingSystem.IsMacOS())
        {
            WakeAllOnMacOS(address);
            return;
        }

        WakeOnLinux(address, int.MaxValue);
    }
}
