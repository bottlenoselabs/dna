// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    public const int MaximumArgumentsLength = 32768;

    public static int ReadArguments(Span<byte> destination)
    {
        if (TargetPlatform.IsMacOS)
        {
            return ReadArgumentsOnMacOS(destination);
        }

        if (TargetPlatform.IsLinux)
        {
            return ReadArgumentsOnLinux(destination);
        }

        if (TargetPlatform.IsBrowser)
        {
            return ReadArgumentsInBrowser(destination);
        }

        return TargetPlatform.IsWindows ? ReadArgumentsOnWindows(destination) : 0;
    }

    private static int RemoveProgramName(Span<byte> destination, int length)
    {
        var programEnd = destination[..length].IndexOf((byte)0);
        if (programEnd < 0)
        {
            return 0;
        }

        var argumentsLength = length - programEnd - 1;
        destination.Slice(programEnd + 1, argumentsLength).CopyTo(destination);
        return argumentsLength;
    }

    private static bool AppendArgument(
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
