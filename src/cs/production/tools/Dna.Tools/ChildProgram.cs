// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Tools;

[PublicAPI]
public partial struct ChildProgram
{
    public const int MaximumArgumentCount = 32;
    public const int MaximumArgumentBytes = 8192;
    public const int MaximumInputBytes = 8192;
    public const int MaximumWriteBytes = ProgramPipe.MaximumWriteBytes;

    private nint _process;
    private nint _input;
    private nint _output;
    private int _exitCode;
    private bool _hasInput;
    private bool _hasOutput;
    private bool _hasEnded;

    public readonly bool IsAlive => _process != 0;

    public static Result<ChildProgram> Create(StringSpan argumentLines)
    {
        return Create(argumentLines, default);
    }

    public static Result<ChildProgram> Create(StringSpan argumentLines, in ChildProgramOptions options)
    {
        var lines = argumentLines.AsUtf8();
        if (lines.Length > MaximumArgumentBytes || lines.Contains((byte)0))
        {
            return Error.Create(ErrorCode.OutOfRange, "A program's arguments can't be longer than {0} bytes, or have a 0 in them."u8, MaximumArgumentBytes);
        }

        if (options.Input.Length > MaximumInputBytes)
        {
            return Error.Create(ErrorCode.OutOfRange, "The input that a program starts with can't be longer than {0} bytes."u8, MaximumInputBytes);
        }

        if (TargetPlatform.IsWindows)
        {
            return CreateOnWindows(lines, options);
        }

        if (TargetPlatform.IsUnix)
        {
            return CreateOnUnix(lines, options);
        }

        return new Error(ErrorCode.NotSupported, "Programs can't be started on this operating system."u8);
    }

    public bool HasEnded(out int exitCode)
    {
        if (IsAlive && !_hasEnded)
        {
            if (TargetPlatform.IsWindows)
            {
                _hasEnded = HasEndedOnWindows(_process, out _exitCode);
            }
            else if (TargetPlatform.IsUnix)
            {
                _hasEnded = HasEndedOnUnix(_process, out _exitCode);
            }
        }

        exitCode = _exitCode;
        return _hasEnded;
    }

    public int ReadOutput(Span<byte> destination, out bool hasEnded)
    {
        hasEnded = !_hasOutput;
        if (hasEnded)
        {
            return 0;
        }

        return ProgramPipe.Read(_output, destination, out hasEnded);
    }

    public readonly Result WriteInput(ReadOnlySpan<byte> bytes)
    {
        return _hasInput ? ProgramPipe.Write(_input, bytes) : new Error(ErrorCode.Destroyed, "A program's input was closed, or given when it started."u8);
    }

    public void Stop()
    {
        if (!IsAlive || HasEnded(out _))
        {
            return;
        }

        if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.EndProcess(_process, StoppedExitCode);
        }
        else if (TargetPlatform.IsUnix)
        {
            _ = Unix.SendSignal((int)_process, InterruptSignal);
        }
    }

    public void CloseInput()
    {
        if (!_hasInput)
        {
            return;
        }

        _hasInput = false;
        if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.CloseHandle(_input);
        }
        else if (TargetPlatform.IsUnix)
        {
            _ = Unix.CloseDescriptor((int)_input);
        }
    }

    public void Destroy()
    {
        CloseInput();
        CloseOutput();
        _ = HasEnded(out _);
        if (IsAlive && TargetPlatform.IsWindows)
        {
            _ = Kernel32.CloseHandle(_process);
        }

        this = default;
    }

    private void CloseOutput()
    {
        if (!_hasOutput)
        {
            return;
        }

        _hasOutput = false;
        if (TargetPlatform.IsWindows)
        {
            _ = Kernel32.CloseHandle(_output);
        }
        else if (TargetPlatform.IsUnix)
        {
            _ = Unix.CloseDescriptor((int)_output);
        }
    }

    private static bool TryWriteWhole(nint pipe, ReadOnlySpan<byte> input)
    {
        var rest = input;
        while (!rest.IsEmpty)
        {
            var part = rest[..Math.Min(rest.Length, MaximumWriteBytes)];
            if (ProgramPipe.Write(pipe, part).IsError)
            {
                return false;
            }

            rest = rest[part.Length..];
        }

        return true;
    }

    private static bool TryTakeArgument(ref ReadOnlySpan<byte> lines, out ReadOnlySpan<byte> argument)
    {
        while (!lines.IsEmpty)
        {
            var length = lines.IndexOf((byte)'\n');
            argument = (length < 0 ? lines : lines[..length]).TrimEnd((byte)'\r');
            lines = length < 0 ? default : lines[(length + 1)..];
            if (!argument.IsEmpty)
            {
                return true;
            }
        }

        argument = default;
        return false;
    }
}
