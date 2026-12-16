// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class CommandLine
{
    public const int MaximumLength = 32768;

    public static int Read(Span<byte> destination)
    {
        if (OperatingSystem.IsMacOS())
        {
            return ReadOnMacOS(destination);
        }

        if (OperatingSystem.IsLinux())
        {
            return ReadOnLinux(destination);
        }

        return OperatingSystem.IsWindows() ? ReadOnWindows(destination) : 0;
    }

    private static bool Append(
        ReadOnlySpan<byte> argument,
        Span<byte> destination,
        ref int length)
    {
        if (length + argument.Length + 1 > destination.Length)
        {
            return false;
        }

        argument.CopyTo(destination[length..]);
        length += argument.Length;
        destination[length++] = 0;
        return true;
    }
}
