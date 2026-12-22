// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    private const long MaximumMemoryInBrowser = 4096 * Megabyte;
    private const int PageSizeInBrowser = 64 * 1024;

    [SupportedOSPlatform("browser")]
    private void GetInBrowser()
    {
        TotalRam = MaximumMemoryInBrowser;
    }
}
