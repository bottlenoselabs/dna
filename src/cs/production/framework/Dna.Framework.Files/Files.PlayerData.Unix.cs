// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

public static partial class Files
{
    [SupportedOSPlatform("macos")]
    private static int WritePlayerDataDirectoryOnMacOS(ReadOnlySpan<byte> id, Span<byte> destination)
    {
        var home = Unix.GetEnvironmentVariable("HOME"u8);
        return IsAbsoluteOnUnix(home) ? WriteDirectory(home, "/Library/Application Support/"u8, id, destination) : -1;
    }

    [SupportedOSPlatform("linux")]
    private static int WritePlayerDataDirectoryOnLinux(ReadOnlySpan<byte> id, Span<byte> destination)
    {
        var data = Unix.GetEnvironmentVariable("XDG_DATA_HOME"u8);
        if (IsAbsoluteOnUnix(data))
        {
            return WriteDirectory(data, "/"u8, id, destination);
        }

        var home = Unix.GetEnvironmentVariable("HOME"u8);
        return IsAbsoluteOnUnix(home) ? WriteDirectory(home, "/.local/share/"u8, id, destination) : -1;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool IsAbsoluteOnUnix(ReadOnlySpan<byte> path)
    {
        return path.StartsWith("/"u8);
    }
}
