// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("windows")]
    private static void WriteLogFileOnWindows(ReadOnlySpan<byte> utf8)
    {
        uint written;
        fixed (byte* start = utf8)
        {
            unsafe
            {
                _ = Kernel32.WriteHandle(LogFile, start, (uint)utf8.Length, &written, 0);
            }
        }
    }
}
