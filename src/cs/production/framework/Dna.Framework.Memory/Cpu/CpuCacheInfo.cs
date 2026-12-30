// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal partial struct CpuCacheInfo
{
    public CpuCacheInfo()
    {
        if (TargetPlatform.IsMacOS)
        {
            GetOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            GetOnWindows();
        }
        else if (TargetPlatform.IsLinux)
        {
            GetOnLinux();
        }
    }

    public int LineSize { get; private set; }

    public long L1DataSize { get; private set; }

    public long L2Size { get; private set; }

    public long L3Size { get; private set; }
}
