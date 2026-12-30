// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    private const int MaximumCallCount = 32;
    private const int MaximumCallLength = 20;

    private static nuint _programBytes;

    internal static nint ProgramStart { get; private set; }

    internal static void FindProgram()
    {
        if (TargetPlatform.IsMacOS)
        {
            FindProgramOnMacOS();
        }
        else if (TargetPlatform.IsWindows)
        {
            FindProgramOnWindows();
        }
    }

    private static void WriteCallsToHere()
    {
        if (_programBytes == 0)
        {
            return;
        }

        Span<nint> calls = stackalloc nint[MaximumCallCount];
        if (TargetPlatform.IsMacOS)
        {
            WriteCalls(calls[..ReadCallsOnMacOS(calls)]);
        }
        else if (TargetPlatform.IsWindows)
        {
            WriteCalls(calls[..ReadCallsOnWindows(calls)]);
        }
    }

    private static void WriteCalls(ReadOnlySpan<nint> calls)
    {
        Span<byte> line = stackalloc byte[4 + (MaximumCallCount * MaximumCallLength)];
        "at"u8.CopyTo(line);
        var length = 2;
        foreach (var call in calls)
        {
            var offset = (nuint)(call - ProgramStart);
            if (offset < _programBytes)
            {
                " +0x"u8.CopyTo(line[length..]);
                length += 4;
                length += WriteHexadecimal(line[length..], offset);
            }
        }

        if (length > 2)
        {
            line[length] = (byte)'\n';
            line = line[..(length + 1)];
            WriteLogFile(line);
            WriteStandardError(line);
        }
    }

    private static int WriteHexadecimal(Span<byte> destination, nuint value)
    {
        var digitCount = 1;
        for (var rest = value >> 4; rest != 0; rest >>= 4)
        {
            digitCount++;
        }

        for (var i = digitCount - 1; i >= 0; i--)
        {
            destination[i] = "0123456789abcdef"u8[(int)(value & 15)];
            value >>= 4;
        }

        return digitCount;
    }
}
