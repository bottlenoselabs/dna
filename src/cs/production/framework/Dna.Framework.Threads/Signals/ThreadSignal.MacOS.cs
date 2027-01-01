// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    private const uint NoFlags = 0;
    private const uint AbsoluteTimeClock = 32;

    [SupportedOSPlatform("macos")]
    public static unsafe void WaitOnMacOS(
        int* address,
        int value,
        TimeSpan longest)
    {
        if (longest <= TimeSpan.Zero)
        {
            return;
        }

        var nanoseconds = (ulong)longest.Ticks * TimeSpan.NanosecondsPerTick;
        unsafe
        {
            _ = MacOS.WaitOnAddressWithTimeout(
                address,
                (uint)value,
                sizeof(int),
                NoFlags,
                AbsoluteTimeClock,
                nanoseconds);
        }
    }

    [SupportedOSPlatform("macos")]
    private static void WaitOnMacOS(
        int* address,
        int value)
    {
        unsafe
        {
            _ = MacOS.WaitOnAddress(address, (uint)value, sizeof(int), NoFlags);
        }
    }

    [SupportedOSPlatform("macos")]
    private static void WakeOnMacOS(
        int* address,
        int count)
    {
        for (var i = 0; i < count; i++)
        {
            unsafe
            {
                if (MacOS.WakeOneByAddress(address, sizeof(int), NoFlags) != 0)
                {
                    return;
                }
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static void WakeAllOnMacOS(int* address)
    {
        unsafe
        {
            _ = MacOS.WakeAllByAddress(address, sizeof(int), NoFlags);
        }
    }
}
