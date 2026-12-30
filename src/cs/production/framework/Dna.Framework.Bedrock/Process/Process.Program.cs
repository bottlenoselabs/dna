// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int MaximumProgramLength = 4096;
    private const int MaximumProgramArgumentCount = 4;

    public static bool StartProgram(
        ReadOnlySpan<byte> path,
        ReadOnlySpan<byte> arguments,
        bool isInFront)
    {
        var isTooLong = path.Length + arguments.Length > MaximumProgramLength || arguments.Count((byte)0) > MaximumProgramArgumentCount;
        var hasSeparator = arguments.IndexOfAny((byte)' ', (byte)'\t', (byte)'"') >= 0;
        if (path.IsEmpty || isTooLong || hasSeparator || (!arguments.IsEmpty && arguments[^1] != 0))
        {
            return false;
        }

        if (TargetPlatform.IsMacOS)
        {
            return StartProgramOnMacOS(path, arguments, isInFront);
        }

        return TargetPlatform.IsWindows && StartProgramOnWindows(path, arguments);
    }

    public static void EndAtOnce(int exitCode)
    {
        if (TargetPlatform.IsMacOS)
        {
            MacOS.EndProcess(exitCode);
        }
        else if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.EndProcess(Kernel32.GetCurrentProcess(), (uint)exitCode);
        }
    }
}
