// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Tools;

public partial struct ChildProgram
{
    private const int StandardInput = 0;
    private const int DontWaitFlag = 1;
    private const int FileActionsBytes = 128;
    private const int SignalMask = 0x7F;
    private const int UnknownExitCode = -1;
    private const int AttributesBytes = 512;
    private const short DefaultSignalsFlag = 4;
    private const uint InterruptAndTerminateSignals = (1U << 1) | (1U << 14);
    private const nuint CloseOnExecRequestOnLinux = 0x5451;
    private const nuint CloseOnExecRequestOnMacOS = 0x20006601;
    private const int SignalExitCode = 128;

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static Result<ChildProgram> CreateOnUnix(ReadOnlySpan<byte> argumentLines)
    {
        Span<byte> text = stackalloc byte[MaximumArgumentBytes + 1];
        Span<int> starts = stackalloc int[MaximumArgumentCount];
        var textLength = 0;
        var count = 0;
        while (TryTakeArgument(ref argumentLines, out var argument))
        {
            if (count == MaximumArgumentCount)
            {
                return Error.Create(ErrorCode.OutOfRange, "A program can't have more than {0} arguments."u8, MaximumArgumentCount);
            }

            starts[count] = textLength;
            count++;
            argument.CopyTo(text[textLength..]);
            textLength += argument.Length;
            text[textLength] = 0;
            textLength++;
        }

        if (count == 0)
        {
            return new Error(ErrorCode.OutOfRange, "A program to start needs a name."u8);
        }

        Span<int> pipe = stackalloc int[2];
        int processId;
        int error;
        fixed (byte* textStart = text)
        {
            fixed (int* pipeStart = pipe)
            {
                unsafe
                {
                    if (Unix.CreatePipe(pipeStart) != 0)
                    {
                        return new Error(ErrorCode.NativeFunctionFailed, "A pipe to a program couldn't be made."u8);
                    }

                    _ = Unix.ControlDescriptor(pipe[1], TargetPlatform.IsMacOS ? CloseOnExecRequestOnMacOS : CloseOnExecRequestOnLinux);
                    var arguments = stackalloc byte*[MaximumArgumentCount + 1];
                    for (var i = 0; i < count; i++)
                    {
                        arguments[i] = textStart + starts[i];
                    }

                    arguments[count] = null;
                    error = Spawn(arguments, pipe[0], out processId);
                }
            }
        }

        _ = Unix.CloseDescriptor(pipe[0]);
        if (error != 0)
        {
            _ = Unix.CloseDescriptor(pipe[1]);
            return Error.Create(ErrorCode.NativeFunctionFailed, "The program '{0}' couldn't be started: error {1}."u8, text[..text.IndexOf((byte)0)], error);
        }

        return new ChildProgram
        {
            _process = processId,
            _input = pipe[1],
            _hasInput = true
        };
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static unsafe int Spawn(
        byte** arguments,
        int inputToRead,
        out int processId)
    {
        var started = 0;
        int error;
        unsafe
        {
            var environment = GetEnvironment();
            var actions = stackalloc nint[FileActionsBytes / sizeof(long)];
            _ = Unix.InitializeProcessFileActions(actions);
            _ = Unix.AddDuplicateDescriptorAction(actions, inputToRead, StandardInput);
            if (inputToRead != StandardInput)
            {
                _ = Unix.AddCloseDescriptorAction(actions, inputToRead);
            }

            var attributes = stackalloc nint[AttributesBytes / sizeof(long)];
            _ = Unix.InitializeProcessAttributes(attributes);
            if (TargetPlatform.IsMacOS)
            {
                var signals = InterruptAndTerminateSignals;
                _ = MacOS.SetProcessDefaultSignals(attributes, &signals);
                _ = MacOS.SetProcessFlags(attributes, DefaultSignalsFlag);
            }

            error = Unix.CreateProcess(
                &started,
                arguments[0],
                actions,
                attributes,
                arguments,
                environment);
            _ = Unix.DestroyProcessAttributes(attributes);
            _ = Unix.DestroyProcessFileActions(actions);
        }

        processId = started;
        return error;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static unsafe byte** GetEnvironment()
    {
        unsafe
        {
            if (TargetPlatform.IsMacOS)
            {
                return *MacOS.GetEnvironment();
            }

            var environment = (byte***)Unix.FindFunction(0, "environ"u8);
            return environment == null ? null : *environment;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool HasEndedOnUnix(nint process, out int exitCode)
    {
        Span<int> status = stackalloc int[1];
        int ended;
        fixed (int* statusStart = status)
        {
            unsafe
            {
                ended = Unix.WaitForProcess((int)process, statusStart, DontWaitFlag);
            }
        }

        if (ended < 0)
        {
            exitCode = UnknownExitCode;
            return true;
        }

        var signal = status[0] & SignalMask;
        exitCode = signal == 0 ? (status[0] >> 8) & 0xFF : SignalExitCode + signal;
        return ended != 0;
    }
}
