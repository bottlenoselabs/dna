// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Unix
{
    private const int ReadOnlyFlagInBrowser = 0x04000000;

    [SupportedOSPlatform("browser")]
    private static unsafe int OpenToReadInBrowser(byte* path)
    {
        unsafe
        {
            return OpenInBrowser(path, ReadOnlyFlagInBrowser);
        }
    }

    [SupportedOSPlatform("browser")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "__wasilibc_open_nomode")]
    private static unsafe partial int OpenInBrowser(
        byte* path,
        int flags);
}
