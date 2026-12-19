// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class ThreadSignal
{
    [SupportedOSPlatform("windows")]
    private static void WaitOnWindows(
        int* address,
        int value)
    {
        unsafe
        {
            _ = WaitOnAddressOnWindows(address, &value, sizeof(int), null);
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WakeOnWindows(
        int* address,
        int count)
    {
        for (var i = 0; i < count; i++)
        {
            unsafe
            {
                WakeOneOnWindows(address);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WakeAllOnWindows(int* address)
    {
        unsafe
        {
            WakeAllByAddressOnWindows(address);
        }
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWaitOnAddress")]
    private static unsafe partial int WaitOnAddressOnWindows(
        int* address,
        int* value,
        nuint size,
        long* timeout);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWakeAddressSingle")]
    private static unsafe partial void WakeOneOnWindows(int* address);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWakeAddressAll")]
    private static unsafe partial void WakeAllByAddressOnWindows(int* address);
}
