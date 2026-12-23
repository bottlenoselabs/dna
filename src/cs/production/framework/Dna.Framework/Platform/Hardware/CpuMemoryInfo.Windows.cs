// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    [SupportedOSPlatform("windows")]
    private void GetOnWindows()
    {
        LargePageSize = (long)Kernel32.GetLargePageMinimum();
        var status = GetMemoryStatus();
        TotalRam = (long)status.TotalPhys;
    }

    [SupportedOSPlatform("windows")]
    private static long GetAvailableRamOnWindows()
    {
        return (long)GetMemoryStatus().AvailPhys;
    }

    [SupportedOSPlatform("windows")]
    private static int GetPageSizeOnWindows()
    {
        SystemInfo info;
        unsafe
        {
            Kernel32.GetSystemInfo(&info);
        }

        return (int)info.PageSize;
    }

    [SupportedOSPlatform("windows")]
    private static MemoryStatusEx GetMemoryStatus()
    {
        var status = new MemoryStatusEx { Length = (uint)sizeof(MemoryStatusEx) };
        unsafe
        {
            return Kernel32.GlobalMemoryStatusEx(&status) != 0 ? status : default;
        }
    }
}
