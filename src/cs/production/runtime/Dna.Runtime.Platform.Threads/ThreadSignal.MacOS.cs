// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class ThreadSignal
{
    private const uint NoFlags = 0;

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
