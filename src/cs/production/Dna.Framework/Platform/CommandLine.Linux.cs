// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class CommandLine
{
    [SupportedOSPlatform("linux")]
    private static int ReadOnLinux(Span<byte> destination)
    {
        var length = LinuxFile.Read("/proc/self/cmdline\0"u8, destination);
        if (length == LinuxFile.None)
        {
            return 0;
        }

        if (length == destination.Length)
        {
            return -1;
        }

        var programEnd = destination[..length].IndexOf((byte)0);
        if (programEnd < 0)
        {
            return 0;
        }

        var argumentsLength = length - programEnd - 1;
        destination.Slice(programEnd + 1, argumentsLength).CopyTo(destination);
        return argumentsLength;
    }
}
