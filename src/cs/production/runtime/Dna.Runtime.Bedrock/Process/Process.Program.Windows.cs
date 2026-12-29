// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Process
{
    [SupportedOSPlatform("windows")]
    private static bool StartProgramOnWindows(ReadOnlySpan<byte> path, ReadOnlySpan<byte> arguments)
    {
        Span<char> commandLine = stackalloc char[MaximumProgramLength + 4];
        commandLine[0] = '"';
        var length = 1 + Utf16.Write(path, commandLine[1..], out _);
        commandLine[length] = '"';
        commandLine[length + 1] = ' ';
        length += 2;
        var argumentsLength = Utf16.Write(arguments, commandLine[length..], out _);
        commandLine.Slice(length, argumentsLength).Replace('\0', ' ');
        length += argumentsLength;
        commandLine[length] = '\0';
        var startup = new StartupInformation { Bytes = (uint)Unsafe.SizeOf<StartupInformation>() };
        ProcessInformation information;
        fixed (char* commandLineStart = commandLine)
        {
            unsafe
            {
                return Kernel32.CreateProcess(
                    0,
                    commandLineStart,
                    0,
                    0,
                    0,
                    0,
                    0,
                    0,
                    &startup,
                    &information) != 0;
            }
        }
    }
}
