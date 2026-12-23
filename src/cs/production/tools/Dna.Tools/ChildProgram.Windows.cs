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

    [SupportedOSPlatform("windows")]
    private static Result<ChildProgram> CreateOnWindows(ReadOnlySpan<byte> argumentLines)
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
        nint inputToRead;
        nint inputToWrite;
        unsafe
        {
            if (Kernel32.CreatePipe(&inputToRead, &inputToWrite, 0, 0) == 0)
            {
                return new Error(ErrorCode.NativeFunctionFailed, "A pipe to a program couldn't be made."u8);
            }
        }

        var startup = new StartupInformation
        {
            Bytes = (uint)Unsafe.SizeOf<StartupInformation>(),
            Flags = UseStandardHandlesFlag,
            StandardInput = inputToRead,
            StandardOutput = Kernel32.GetStandardHandle(StandardOutputNumber),
            StandardError = Kernel32.GetStandardHandle(StandardErrorNumber)
        };
        _ = Kernel32.SetHandleFlags(inputToRead, InheritFlag, InheritFlag);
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

        _ = Kernel32.CloseHandle(inputToRead);
        if (isStarted == 0)
        {
            _ = Kernel32.CloseHandle(inputToWrite);
            return new Error(ErrorCode.NativeFunctionFailed, "A program couldn't be started: it isn't there, or can't be run."u8);
        }

        _ = Kernel32.CloseHandle(information.Thread);
        return new ChildProgram
        {
            _process = information.Process,
            _input = inputToWrite,
            _hasInput = true
        };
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
