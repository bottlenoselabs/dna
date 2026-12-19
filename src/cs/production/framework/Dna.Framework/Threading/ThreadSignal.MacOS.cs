// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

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
            _ = WaitOnAddressOnMacOS(address, (uint)value, sizeof(int), NoFlags);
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
                if (WakeOneOnMacOS(address, sizeof(int), NoFlags) != 0)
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
            _ = WakeAllByAddressOnMacOS(address, sizeof(int), NoFlags);
        }
    }

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wait_on_address")]
    private static unsafe partial int WaitOnAddressOnMacOS(
        int* address,
        ulong value,
        nuint size,
        uint flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wake_by_address_any")]
    private static unsafe partial int WakeOneOnMacOS(
        int* address,
        nuint size,
        uint flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "os_sync_wake_by_address_all")]
    private static unsafe partial int WakeAllByAddressOnMacOS(
        int* address,
        nuint size,
        uint flags);
}
