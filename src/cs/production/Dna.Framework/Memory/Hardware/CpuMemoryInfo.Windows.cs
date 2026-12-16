// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    [SupportedOSPlatform("windows")]
    private void GetOnWindows()
    {
        LargePageSize = (long)GetLargePageMinimum();
        var status = GetMemoryStatus();
        TotalRam = (long)status.TotalPhys;
    }

    [SupportedOSPlatform("windows")]
    private static long GetAvailableRamOnWindows()
    {
        return (long)GetMemoryStatus().AvailPhys;
    }

    private static int GetPageSizeOnWindows()
    {
        SystemInfo info;
        unsafe
        {
            GetSystemInfo(&info);
        }

        return (int)info.PageSize;
    }

    private static MemoryStatusEx GetMemoryStatus()
    {
        var status = new MemoryStatusEx { Length = (uint)sizeof(MemoryStatusEx) };
        unsafe
        {
            return GlobalMemoryStatusEx(&status) != 0 ? status : default;
        }
    }

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetLargePageMinimum")]
    private static safe partial nuint GetLargePageMinimum();

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetSystemInfo")]
    private static unsafe partial void GetSystemInfo(SystemInfo* info);

    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GlobalMemoryStatusEx")]
    private static unsafe partial int GlobalMemoryStatusEx(MemoryStatusEx* status);
}
