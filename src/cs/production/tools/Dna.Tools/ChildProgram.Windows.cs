// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Tools;

public partial struct ChildProgram
{
    private const int CommandLineCapacity = MaximumArgumentBytes + (4 * MaximumArgumentCount) + 1;
    private const int StandardOutputNumber = -11;
    private const int StandardErrorNumber = -12;
    private const uint InheritFlag = 1;
    private const uint UseStandardHandlesFlag = 0x100;
    private const uint NoWindowFlag = 0x08000000;
    private const uint WaitTimedOut = 0x102;
    private const uint StoppedExitCode = 1;

    [SupportedOSPlatform("windows")]
    private static Result<ChildProgram> CreateOnWindows(ReadOnlySpan<byte> argumentLines, in ChildProgramOptions options)
    {
        Span<char> commandLine = stackalloc char[CommandLineCapacity];
        var length = 0;
        var count = 0;
        while (TryTakeArgument(ref argumentLines, out var argument))
        {
            if (count == MaximumArgumentCount || argument.Contains((byte)'"') || argument.EndsWith("\\"u8))
            {
                return Error.Create(ErrorCode.OutOfRange, "A program can't have more than {0} arguments, or one with a \" in it or a \\ at its end."u8, MaximumArgumentCount);
            }

            count++;
            commandLine[length] = '"';
            length++;
            length += Utf16.Write(argument, commandLine[length..], out _);
            commandLine[length] = '"';
            commandLine[length + 1] = ' ';
            length += 2;
        }

        if (count == 0)
        {
            return new Error(ErrorCode.OutOfRange, "A program to start needs a name."u8);
        }

        commandLine[length] = '\0';
        if (!TryCreatePipe(options.Input.Length, out var inputToRead, out var inputToWrite))
        {
            return new Error(ErrorCode.NativeFunctionFailed, "A pipe to a program couldn't be made."u8);
        }

        nint outputToRead = 0;
        nint outputToWrite = 0;
        var hasPipes = !options.IsOutputRead || TryCreatePipe(0, out outputToRead, out outputToWrite);
        if (!hasPipes || !TryWriteInput(inputToWrite, options.Input))
        {
            CloseHandle(inputToRead);
            CloseHandle(inputToWrite);
            CloseHandle(outputToRead);
            CloseHandle(outputToWrite);
            return new Error(ErrorCode.NativeFunctionFailed, "A program's pipes couldn't be made or written."u8);
        }

        var startup = new StartupInformation
        {
            Bytes = (uint)Unsafe.SizeOf<StartupInformation>(),
            Flags = UseStandardHandlesFlag,
            StandardInput = inputToRead,
            StandardOutput = options.IsOutputRead ? outputToWrite : Kernel32.GetStandardHandle(StandardOutputNumber),
            StandardError = Kernel32.GetStandardHandle(StandardErrorNumber)
        };
        _ = Kernel32.SetHandleFlags(inputToRead, InheritFlag, InheritFlag);
        if (options.IsOutputRead)
        {
            _ = Kernel32.SetHandleFlags(outputToWrite, InheritFlag, InheritFlag);
        }

        ProcessInformation information;
        int isStarted;
        fixed (char* commandLineStart = commandLine)
        {
            unsafe
            {
                isStarted = Kernel32.CreateProcess(
                    0,
                    commandLineStart,
                    0,
                    0,
                    1,
                    Kernel32.GetConsoleWindow() == 0 ? NoWindowFlag : 0,
                    0,
                    0,
                    &startup,
                    &information);
            }
        }

        CloseHandle(inputToRead);
        CloseHandle(outputToWrite);
        if (isStarted == 0)
        {
            CloseHandle(inputToWrite);
            CloseHandle(outputToRead);
            return new Error(ErrorCode.NativeFunctionFailed, "A program couldn't be started: it isn't there, or can't be run."u8);
        }

        _ = Kernel32.CloseHandle(information.Thread);
        if (!options.Input.IsEmpty)
        {
            CloseHandle(inputToWrite);
        }

        return new ChildProgram
        {
            _process = information.Process,
            _input = inputToWrite,
            _output = outputToRead,
            _hasInput = options.Input.IsEmpty,
            _hasOutput = options.IsOutputRead
        };
    }

    [SupportedOSPlatform("windows")]
    private static bool TryCreatePipe(
        int size,
        out nint toRead,
        out nint toWrite)
    {
        nint read;
        nint write;
        int isCreated;
        unsafe
        {
            isCreated = Kernel32.CreatePipe(&read, &write, 0, (uint)size);
        }

        toRead = isCreated == 0 ? 0 : read;
        toWrite = isCreated == 0 ? 0 : write;
        return isCreated != 0;
    }

    [SupportedOSPlatform("windows")]
    private static void CloseHandle(nint handle)
    {
        if (handle != 0)
        {
            _ = Kernel32.CloseHandle(handle);
        }
    }

    [SupportedOSPlatform("windows")]
    private static bool TryWriteInput(nint handle, ReadOnlySpan<byte> input)
    {
        if (input.IsEmpty)
        {
            return true;
        }

        uint written = 0;
        fixed (byte* start = input)
        {
            unsafe
            {
                _ = Kernel32.WriteHandle(handle, start, (uint)input.Length, &written, 0);
            }
        }

        return written == input.Length;
    }

    [SupportedOSPlatform("windows")]
    private static int ReadOutputOnWindows(
        nint handle,
        Span<byte> destination,
        out bool hasEnded)
    {
        Span<uint> count = stackalloc uint[1];
        fixed (uint* countStart = count)
        {
            unsafe
            {
                hasEnded = Kernel32.PeekPipe(handle, null, 0, null, countStart, null) == 0;
            }
        }

        if (hasEnded || count[0] == 0)
        {
            return 0;
        }

        var bytes = Math.Min(count[0], (uint)destination.Length);
        fixed (byte* start = destination)
        {
            fixed (uint* countStart = count)
            {
                unsafe
                {
                    hasEnded = Kernel32.ReadFile(handle, start, bytes, countStart, null) == 0;
                }
            }
        }

        return hasEnded ? 0 : (int)count[0];
    }

    [SupportedOSPlatform("windows")]
    private static bool HasEndedOnWindows(nint process, out int exitCode)
    {
        exitCode = 0;
        if (Kernel32.WaitForHandle(process, 0) == WaitTimedOut)
        {
            return false;
        }

        uint code;
        unsafe
        {
            _ = Kernel32.GetProcessExitCode(process, &code);
        }

        exitCode = (int)code;
        return true;
    }
}
