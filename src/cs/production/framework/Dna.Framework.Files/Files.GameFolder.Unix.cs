// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    [SupportedOSPlatform("macos")]
    private static int ReadExecutablePathOnMacOS(Span<byte> destination)
    {
        var size = (uint)destination.Length;
        fixed (byte* start = destination)
        {
            unsafe
            {
                if (MacOS.GetExecutablePath(start, &size) != 0)
                {
                    return -1;
                }
            }
        }

        var end = destination.IndexOf((byte)0);
        return end < 0 ? -1 : end;
    }

    [SupportedOSPlatform("linux")]
    private static int ReadExecutablePathOnLinux(Span<byte> destination)
    {
        nint length;
        fixed (byte* link = "/proc/self/exe\0"u8)
        fixed (byte* start = destination)
        {
            unsafe
            {
                length = Unix.ReadLink(link, start, destination.Length);
            }
        }

        return length <= 0 || length >= destination.Length ? -1 : (int)length;
    }
}
