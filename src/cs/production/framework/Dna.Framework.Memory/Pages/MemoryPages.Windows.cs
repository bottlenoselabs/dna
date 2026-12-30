// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class MemoryPages
{
    private const uint CommitType = 0x1000;
    private const uint ReserveType = 0x2000;
    private const uint DecommitType = 0x4000;
    private const uint ReleaseType = 0x8000;
    private const uint NoAccessOnWindows = 1;
    private const uint OnlyReadOnWindows = 2;
    private const uint ReadAndWriteOnWindows = 4;
    private const uint GuardOnWindows = 0x100;

    [SupportedOSPlatform("windows")]
    private static byte* ReserveOnWindows(nuint sizeBytes)
    {
        unsafe
        {
            return Kernel32.AllocateVirtualMemory(null, sizeBytes, ReserveType, NoAccessOnWindows);
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool CommitOnWindows(byte* address, nuint sizeBytes)
    {
        unsafe
        {
            return Kernel32.AllocateVirtualMemory(address, sizeBytes, CommitType, ReadAndWriteOnWindows) != null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool CommitGuardOnWindows(byte* address, nuint sizeBytes)
    {
        unsafe
        {
            return Kernel32.AllocateVirtualMemory(address, sizeBytes, CommitType, ReadAndWriteOnWindows | GuardOnWindows) != null;
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool DecommitOnWindows(
        byte* address,
        nuint sizeBytes,
        bool staysReadable)
    {
        unsafe
        {
            if (Kernel32.FreeVirtualMemory(address, sizeBytes, DecommitType) == 0)
            {
                return false;
            }

            if (staysReadable)
            {
                _ = Kernel32.AllocateVirtualMemory(address, sizeBytes, CommitType, OnlyReadOnWindows);
            }
        }

        return true;
    }

    [SupportedOSPlatform("windows")]
    private static void ReleaseOnWindows(byte* address)
    {
        unsafe
        {
            _ = Kernel32.FreeVirtualMemory(address, 0, ReleaseType);
        }
    }
}
