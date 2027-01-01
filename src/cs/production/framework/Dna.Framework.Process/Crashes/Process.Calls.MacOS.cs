// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static partial class Process
{
    [SupportedOSPlatform("macos")]
    private static void FindProgramOnMacOS()
    {
        fixed (byte* segment = "__TEXT\0"u8)
        {
            unsafe
            {
                nuint bytes = 0;
                ProgramStart = MacOS.GetProgramHeader();
                _ = MacOS.GetSegment(ProgramStart, segment, &bytes);
                _programBytes = bytes;
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static int ReadCallsOnMacOS(Span<nint> destination)
    {
        fixed (nint* start = destination)
        {
            unsafe
            {
                return MacOS.ReadCalls(start, destination.Length);
            }
        }
    }

    [SupportedOSPlatform("macos")]
    private static void WriteCallsToCrashOnMacOS(SignalContext* context)
    {
        Span<nint> calls = stackalloc nint[MaximumCallCount];
        unsafe
        {
            var registers = context->Registers;
            var isInProgram = (nuint)(registers->Instruction - ProgramStart) < _programBytes;
            calls[0] = isInProgram ? registers->Instruction + 1 : registers->ReturnAddress;
            var count = 1;
            var frame = registers->Frame;
            while (count < calls.Length && frame != 0 && frame % sizeof(nint) == 0)
            {
                var callerFrame = ((nint*)frame)[0];
                calls[count] = ((nint*)frame)[1];
                count++;
                frame = callerFrame > frame ? callerFrame : 0;
            }

            WriteCalls(calls[..count]);
        }
    }
}
