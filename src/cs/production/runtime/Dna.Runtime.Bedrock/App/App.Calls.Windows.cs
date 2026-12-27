// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class App
{
    private const int HeaderPositionOffset = 0x3C;
    private const int ImageBytesOffset = 0x50;

    [SupportedOSPlatform("windows")]
    private static void FindProgramOnWindows()
    {
        unsafe
        {
            ProgramStart = Kernel32.GetModuleHandle(null);
            var header = ProgramStart + *(int*)(ProgramStart + HeaderPositionOffset);
            _programBytes = *(uint*)(header + ImageBytesOffset);
        }
    }

    [SupportedOSPlatform("windows")]
    private static int ReadCallsOnWindows(Span<nint> destination)
    {
        fixed (nint* start = destination)
        {
            unsafe
            {
                return Kernel32.ReadCalls(0, (uint)destination.Length, start, null);
            }
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WriteCallsToCrashOnWindows(nint crashAddress)
    {
        Span<nint> calls = stackalloc nint[MaximumCallCount];
        calls = calls[..ReadCallsOnWindows(calls)];
        var crashIndex = calls.IndexOf(crashAddress);
        if (crashIndex >= 0)
        {
            calls = calls[crashIndex..];
            calls[0]++;
        }

        WriteCalls(calls);
    }
}
