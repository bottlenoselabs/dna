// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    private const int MaximumWindowsPathLength = 32768;

    [SupportedOSPlatform("windows")]
    private static int ReadExecutablePathOnWindows(Span<byte> destination)
    {
        Span<char> path = stackalloc char[MaximumWindowsPathLength];
        uint length;
        fixed (char* start = path)
        {
            unsafe
            {
                length = GetModuleFileName(0, start, (uint)path.Length);
            }
        }

        if (length == 0 || length >= path.Length)
        {
            return -1;
        }

        var written = StringUtf8.Write(path[..(int)length], destination, out var isWhole);
        return isWhole ? written : -1;
    }

    [SupportedOSPlatform("windows")]
    [LibraryImport(NativeLibraries.Kernel32, EntryPoint = "GetModuleFileNameW")]
    private static unsafe partial uint GetModuleFileName(
        nint module,
        char* path,
        uint size);
}
