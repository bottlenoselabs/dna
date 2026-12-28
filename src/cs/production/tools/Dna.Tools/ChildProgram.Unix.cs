// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Tools;

public partial struct ChildProgram
{
    private const int StandardInput = 0;
    private const int StandardOutput = 1;
    private const int NoDescriptor = -1;
    private const int InterruptSignal = 2;
    private const int InputPartBytes = 512;
    private const short ReadEvent = 1;
    private const short WriteEvent = 4;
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
    private static Result<ChildProgram> CreateOnUnix(ReadOnlySpan<byte> argumentLines, in ChildProgramOptions options)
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

        Span<int> input = [NoDescriptor, NoDescriptor];
        Span<int> output = [NoDescriptor, NoDescriptor];
        if (!TryCreatePipe(input) || (options.IsOutputRead && !TryCreatePipe(output)))
        {
            ClosePipe(input);
            return new Error(ErrorCode.NativeFunctionFailed, "A pipe to a program couldn't be made."u8);
        }

        KeepFromPrograms(input[1]);
        KeepFromPrograms(output[0]);
        if (!TryWriteInput(input[1], options.Input))
        {
            ClosePipe(input);
            ClosePipe(output);
            return new Error(ErrorCode.NativeFunctionFailed, "A program's input couldn't be written."u8);
        }

        int processId;
        int error;
        fixed (byte* textStart = text)
        {
            unsafe
            {
                var arguments = stackalloc byte*[MaximumArgumentCount + 1];
                for (var i = 0; i < count; i++)
                {
                    arguments[i] = textStart + starts[i];
                }

                arguments[count] = null;
                error = Spawn(
                    arguments,
                    input[0],
                    output[1],
                    out processId);
            }
        }

        if (error != 0)
        {
            ClosePipe(input);
            ClosePipe(output);
            return Error.Create(ErrorCode.NativeFunctionFailed, "The program '{0}' couldn't be started: error {1}."u8, text[..text.IndexOf((byte)0)], error);
        }

        CloseDescriptor(input[0]);
        CloseDescriptor(output[1]);
        if (!options.Input.IsEmpty)
        {
            CloseDescriptor(input[1]);
        }

        return new ChildProgram
        {
            _process = processId,
            _input = input[1],
            _output = output[0],
            _hasInput = options.Input.IsEmpty,
            _hasOutput = options.IsOutputRead
        };
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryCreatePipe(Span<int> descriptors)
    {
        fixed (int* start = descriptors)
        {
            unsafe
            {
                return Unix.CreatePipe(start) == 0;
            }
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void ClosePipe(ReadOnlySpan<int> descriptors)
    {
        CloseDescriptor(descriptors[0]);
        CloseDescriptor(descriptors[1]);
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void CloseDescriptor(int descriptor)
    {
        if (descriptor != NoDescriptor)
        {
            _ = Unix.CloseDescriptor(descriptor);
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static void KeepFromPrograms(int descriptor)
    {
        if (descriptor != NoDescriptor)
        {
            _ = Unix.ControlDescriptor(descriptor, TargetPlatform.IsMacOS ? CloseOnExecRequestOnMacOS : CloseOnExecRequestOnLinux);
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool TryWriteInput(int descriptor, ReadOnlySpan<byte> input)
    {
        var rest = input;
        while (!rest.IsEmpty)
        {
            if (!IsReady(descriptor, WriteEvent))
            {
                return false;
            }

            nint written;
            fixed (byte* start = rest)
            {
                unsafe
                {
                    written = Unix.WriteDescriptor(descriptor, start, Math.Min(rest.Length, InputPartBytes));
                }
            }

            if (written <= 0)
            {
                return false;
            }

            rest = rest[(int)written..];
        }

        return true;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static int ReadOutputOnUnix(
        int descriptor,
        Span<byte> destination,
        out bool hasEnded)
    {
        hasEnded = false;
        if (!IsReady(descriptor, ReadEvent))
        {
            return 0;
        }

        nint read;
        fixed (byte* start = destination)
        {
            unsafe
            {
                read = Unix.ReadDescriptor(descriptor, start, (nuint)destination.Length);
            }
        }

        hasEnded = read <= 0;
        return hasEnded ? 0 : (int)read;
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static bool IsReady(int descriptor, short events)
    {
        var poll = new PollDescriptor
        {
            Descriptor = descriptor,
            Events = events
        };
        unsafe
        {
            return Unix.WaitForDescriptors(&poll, 1, 0) > 0;
        }
    }

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static unsafe int Spawn(
        byte** arguments,
        int inputToRead,
        int outputToWrite,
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

            if (outputToWrite != NoDescriptor && outputToWrite != StandardOutput)
            {
                _ = Unix.AddDuplicateDescriptorAction(actions, outputToWrite, StandardOutput);
                _ = Unix.AddCloseDescriptorAction(actions, outputToWrite);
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
