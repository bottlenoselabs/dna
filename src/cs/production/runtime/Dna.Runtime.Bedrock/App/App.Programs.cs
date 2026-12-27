// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    private const int MaximumProgramLength = 4096;

    public static bool StartProgram(ReadOnlySpan<byte> path, ReadOnlySpan<byte> argument)
    {
        if (path.IsEmpty || path.Length + argument.Length > MaximumProgramLength)
        {
            return false;
        }

        if (TargetPlatform.IsMacOS)
        {
            return StartProgramOnMacOS(path, argument);
        }

        return TargetPlatform.IsWindows && StartProgramOnWindows(path, argument);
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
