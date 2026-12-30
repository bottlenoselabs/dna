// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Ntdll
{
    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWaitOnAddress")]
    public static unsafe partial int WaitOnAddress(
        int* address,
        int* value,
        nuint size,
        long* timeout);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWakeAddressSingle")]
    public static unsafe partial void WakeOneByAddress(int* address);

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Ntdll, EntryPoint = "RtlWakeAddressAll")]
    public static unsafe partial void WakeAllByAddress(int* address);
}
