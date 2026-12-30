// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class MemoryPages
{
    private const int NoAccess = 0;
    private const int OnlyRead = 1;
    private const int ReadAndWrite = 3;
    private const int AtAddressFlag = 0x10;
    private const int PrivateFlagsOnMacOS = 0x1002;
    private const int PrivateFlagsOnLinux = 0x22;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int PrivateFlags => TargetPlatform.IsMacOS ? PrivateFlagsOnMacOS : PrivateFlagsOnLinux;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static byte* ReserveOnUnix(nuint sizeBytes)
    {
        unsafe
        {
            var address = Unix.MapMemory(null, sizeBytes, NoAccess, PrivateFlags, -1, 0);
            return (nint)address == -1 ? null : address;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool CommitOnUnix(byte* address, nuint sizeBytes)
    {
        unsafe
        {
            return Unix.ProtectMemory(address, sizeBytes, ReadAndWrite) == 0;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool DecommitOnUnix(
        byte* address,
        nuint sizeBytes,
        bool staysReadable)
    {
        unsafe
        {
            return Unix.MapMemory(address, sizeBytes, staysReadable ? OnlyRead : NoAccess, PrivateFlags | AtAddressFlag, -1, 0) == address;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void ReleaseOnUnix(byte* address, nuint sizeBytes)
    {
        unsafe
        {
            _ = Unix.UnmapMemory(address, sizeBytes);
        }
    }
}
