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
                    if (CreatePipe(pipeStart) != 0)
                    {
                        return new Error(ErrorCode.NativeFunctionFailed, "A pipe to a program couldn't be made."u8);
                    }

                    _ = ControlDescriptor(pipe[1], TargetPlatform.IsMacOS ? CloseOnExecRequestOnMacOS : CloseOnExecRequestOnLinux);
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
            _ = InitializeFileActions(actions);
            _ = AddDuplicate(actions, inputToRead, StandardInput);
            if (inputToRead != StandardInput)
            {
                _ = AddClose(actions, inputToRead);
            }

            var attributes = stackalloc nint[AttributesBytes / sizeof(long)];
            _ = InitializeAttributes(attributes);
            if (TargetPlatform.IsMacOS)
            {
                var signals = InterruptAndTerminateSignals;
                _ = SetDefaultSignals(attributes, &signals);
                _ = SetFlags(attributes, DefaultSignalsFlag);
            }

            error = SpawnFromPath(
                &started,
                arguments[0],
                actions,
                attributes,
                arguments,
                environment);
            _ = DestroyAttributes(attributes);
            _ = DestroyFileActions(actions);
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
                return *GetEnvironmentOnMacOS();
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
                ended = WaitForProcess((int)process, statusStart, DontWaitFlag);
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

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "pipe")]
    private static unsafe partial int CreatePipe(int* descriptors);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "ioctl")]
    private static safe partial int ControlDescriptor(int descriptor, nuint request);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "waitpid")]
    private static unsafe partial int WaitForProcess(
        int process,
        int* status,
        int flags);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_init")]
    private static unsafe partial int InitializeFileActions(nint* actions);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_destroy")]
    private static unsafe partial int DestroyFileActions(nint* actions);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_adddup2")]
    private static unsafe partial int AddDuplicate(
        nint* actions,
        int descriptor,
        int newDescriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawn_file_actions_addclose")]
    private static unsafe partial int AddClose(nint* actions, int descriptor);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnp")]
    private static unsafe partial int SpawnFromPath(
        int* process,
        byte* name,
        nint* actions,
        nint* attributes,
        byte** arguments,
        byte** environment);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "_NSGetEnviron")]
    private static unsafe partial byte*** GetEnvironmentOnMacOS();

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_init")]
    private static unsafe partial int InitializeAttributes(nint* attributes);

    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.C, EntryPoint = "posix_spawnattr_destroy")]
    private static unsafe partial int DestroyAttributes(nint* attributes);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "posix_spawnattr_setflags")]
    private static unsafe partial int SetFlags(nint* attributes, short flags);

    [SupportedOSPlatform("macos")]
    [LibraryImport(NativeLibraries.System, EntryPoint = "posix_spawnattr_setsigdefault")]
    private static unsafe partial int SetDefaultSignals(nint* attributes, uint* signals);
}
