// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Runtime;

internal static partial class Process
{
    private const int HeaderPositionOffset = 0x3C;
    private const int ImageBytesOffset = 0x50;
    private const int MaximumModulePathLength = 1024;
    private const int MaximumModuleNameLength = 64;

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
    private static void WriteCallsToCrashOnWindows(ThreadRegisters* crashRegisters)
    {
        Span<byte> memory = stackalloc byte[Unsafe.SizeOf<ThreadRegisters>() + ThreadRegisters.Alignment];
        Span<nint> calls = stackalloc nint[MaximumCallCount];
        unsafe
        {
            var address = (nint)Unsafe.AsPointer(ref memory[0]);
            var registers = (ThreadRegisters*)(address + ThreadRegisters.Alignment - (address % ThreadRegisters.Alignment));
            *registers = *crashRegisters;
            var crashAddress = registers->Instruction;
            if ((nuint)(crashAddress - ProgramStart) >= _programBytes)
            {
                WriteAddressOutsideProgramOnWindows(crashAddress);
            }

            calls[0] = crashAddress + 1;
            var count = 1;
            while (count < calls.Length && ReturnToCallerOnWindows(registers, count == 1))
            {
                calls[count] = registers->Instruction;
                count++;
            }

            WriteCalls(calls[..count]);
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool ReturnToCallerOnWindows(ThreadRegisters* registers, bool isWhereItCrashed)
    {
        unsafe
        {
            nint stackStart;
            nint stackEnd;
            Kernel32.GetStackLimits(&stackStart, &stackEnd);
            if (registers->Stack < stackStart || registers->Stack > stackEnd - sizeof(nint))
            {
                return false;
            }

            nint module;
            var functionEntry = Kernel32.FindFunctionEntry(registers->Instruction, &module, 0);
            if (functionEntry == 0)
            {
                if (!isWhereItCrashed)
                {
                    return false;
                }

                registers->Instruction = *(nint*)registers->Stack;
                registers->Stack += sizeof(nint);
            }
            else
            {
                nint handlerData;
                nint frame;
                _ = Kernel32.ReturnFromFunction(0, module, registers->Instruction, functionEntry, registers, &handlerData, &frame, 0);
            }

            return registers->Instruction != 0;
        }
    }

    [SupportedOSPlatform("windows")]
    private static void WriteAddressOutsideProgramOnWindows(nint address)
    {
        Span<char> path = stackalloc char[MaximumModulePathLength];
        var name = path[..0];
        nint module;
        unsafe
        {
            if (Kernel32.FindModule(address, &module) != 0)
            {
                fixed (char* start = path)
                {
                    name = path[..(int)Kernel32.GetModuleFilePath(module, start, (uint)path.Length)];
                }
            }
        }

        name = name[(name.LastIndexOf('\\') + 1)..];
        name = name[..Math.Min(name.Length, MaximumModuleNameLength)];
        Span<byte> line = stackalloc byte[MaximumModuleNameLength + MaximumCallLength + 12];
        "crashed at "u8.CopyTo(line);
        var length = 11;
        foreach (var character in name)
        {
            line[length] = character < 128 ? (byte)character : (byte)'?';
            length++;
        }

        var prefix = name.IsEmpty ? "0x"u8 : " +0x"u8;
        var offset = name.IsEmpty ? address : address - module;
        prefix.CopyTo(line[length..]);
        length += prefix.Length;
        length += WriteHexadecimal(line[length..], (nuint)offset);
        line[length] = (byte)'\n';
        line = line[..(length + 1)];
        WriteLogFile(line);
        WriteStandardError(line);
    }
}
