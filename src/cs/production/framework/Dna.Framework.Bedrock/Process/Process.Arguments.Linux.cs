// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("linux")]
    private static int ReadArgumentsOnLinux(Span<byte> destination)
    {
        var length = Unix.ReadFile("/proc/self/cmdline"u8, destination);
        if (length < 0)
        {
            return 0;
        }

        if (length == destination.Length)
        {
            return -1;
        }

        return RemoveProgramName(destination, length);
    }
}
