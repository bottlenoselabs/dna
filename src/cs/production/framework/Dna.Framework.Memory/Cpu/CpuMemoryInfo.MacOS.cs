// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    private const int HostVmInfo64 = 4;

    [SupportedOSPlatform("macos")]
    private static long GetSysctlNumber(ReadOnlySpan<byte> name)
    {
        long value = 0;
        var size = (nuint)sizeof(long);
        fixed (byte* nameBytes = name)
        {
            unsafe
            {
                return MacOS.ReadSystemValue(nameBytes, &value, &size, null, 0) == 0 ? value : 0;
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private readonly long GetAvailableRamOnMacOS()
    {
        VmStatistics64 statistics;
        var count = (uint)(sizeof(VmStatistics64) / sizeof(uint));
        unsafe
        {
            if (MacOS.GetHostStatistics(MacOS.GetHost(), HostVmInfo64, &statistics, &count) != 0)
            {
                return 0;
            }
        }

        var pageCount = (long)statistics.FreeCount + statistics.InactiveCount + statistics.PurgeableCount + statistics.SpeculativeCount;
        return pageCount * PageSize;
    }
}
