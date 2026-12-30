// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal partial struct CpuCacheInfo
{
    [SupportedOSPlatform("macos")]
    internal static long GetSysctlNumber(ReadOnlySpan<byte> name)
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
    private void GetOnMacOS()
    {
        LineSize = (int)GetSysctlNumber("hw.cachelinesize\0"u8);

        if (GetSysctlNumber("hw.nperflevels\0"u8) > 1)
        {
            L1DataSize = GetSysctlNumber("hw.perflevel0.l1dcachesize\0"u8);
            L2Size = GetSysctlNumber("hw.perflevel0.l2cachesize\0"u8);
            L3Size = GetSysctlNumber("hw.perflevel0.l3cachesize\0"u8);
        }
        else
        {
            L1DataSize = GetSysctlNumber("hw.l1dcachesize\0"u8);
            L2Size = GetSysctlNumber("hw.l2cachesize\0"u8);
            L3Size = GetSysctlNumber("hw.l3cachesize\0"u8);
        }
    }
}
