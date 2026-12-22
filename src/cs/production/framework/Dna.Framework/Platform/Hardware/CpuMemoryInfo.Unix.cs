// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public partial struct CpuMemoryInfo
{
    [SupportedOSPlatform("browser")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "getpagesize")]
    private static safe partial int GetPageSizeOnUnix();
}
