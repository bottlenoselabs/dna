// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal ref struct AppCommandLine
{
    public bool IsWithoutWindow;
    public bool IsWithoutGpu;
    public bool AreBudgetsHard;
    public bool IsSafeMode;
    public bool IsCrashed;
    public bool IsStartedByStudio;
    public bool IsShownInStudio;
    public bool HasFrameTime;
    public TimeSpan FrameTime;
    public bool HasFrameCount;
    public long FrameCount;
    public int? WorkerThreadCount;
    public StringSpan RecordInput;
    public StringSpan ReplayInput;
    public StringSpan ImageFolder;
    public bool HasImageInterval;
    public long ImageInterval;
    public StringSpan WorldFile;
    public MultiplayerMatchOptions Match;
    public StringSpan UnknownArgument;

    public static ReadOnlySpan<byte> SafeMode => "--safe-mode"u8;

    public static ReadOnlySpan<byte> Crashed => "--dna-crashed"u8;

    public static Result Read(ReadOnlySpan<byte> arguments, out AppCommandLine commandLine)
    {
        commandLine = default;
        while (!arguments.IsEmpty)
        {
            var argument = TakeArgument(ref arguments);
            var equals = argument.IndexOf((byte)'=');
            var name = equals < 0 ? argument : argument[..equals];
            if (argument.SequenceEqual("--no-window"u8))
            {
                commandLine.IsWithoutWindow = true;
                continue;
            }

            if (argument.SequenceEqual("--no-gpu"u8))
            {
                commandLine.IsWithoutGpu = true;
                continue;
            }

            if (argument.SequenceEqual("--hard-budgets"u8))
            {
                commandLine.AreBudgetsHard = true;
                continue;
            }

            if (argument.SequenceEqual(SafeMode))
            {
                commandLine.IsSafeMode = true;
                continue;
            }

            if (argument.SequenceEqual(Crashed))
            {
                commandLine.IsCrashed = true;
                continue;
            }

            if (argument.SequenceEqual("--studio"u8))
            {
                commandLine.IsStartedByStudio = true;
                continue;
            }

            if (argument.SequenceEqual("--studio-view"u8))
            {
                commandLine.IsShownInStudio = true;
                continue;
            }

            if (name.SequenceEqual("--host"u8))
            {
                var hasPort = equals >= 0 || (!arguments.IsEmpty && Utf8.IsDigits(arguments[..1]));
                var port = hasPort && equals < 0 ? TakeArgument(ref arguments) : argument[(equals + 1)..];
                if (!ReadHost(hasPort, port, ref commandLine))
                {
                    return new Error(ErrorCode.NotParsed, "The command line's --host needs a port from 1 to 65535, or nothing, such as --host 36210."u8);
                }

                continue;
            }

            var isJoin = name.SequenceEqual("--join"u8);
            var isNetworkDelay = name.SequenceEqual("--network-delay"u8);
            var isFrameCount = name.SequenceEqual("--frame-count"u8);
            var isFrameTime = name.SequenceEqual("--frame-time"u8);
            var isWorkerThreadCount = name.SequenceEqual("--worker-thread-count"u8);
            var isRecordInput = name.SequenceEqual("--record-input"u8);
            var isReplayInput = name.SequenceEqual("--replay-input"u8);
            var isImageFolder = name.SequenceEqual("--image-folder"u8);
            var isImageInterval = name.SequenceEqual("--image-interval"u8);
            var isWorldFile = name.SequenceEqual("--world-file"u8);
            if (!isJoin && !isNetworkDelay && !isFrameCount && !isFrameTime && !isWorkerThreadCount && !isRecordInput && !isReplayInput && !isImageFolder && !isImageInterval && !isWorldFile)
            {
                if (commandLine.UnknownArgument.IsEmpty)
                {
                    commandLine.UnknownArgument = argument;
                }

                continue;
            }

            var value = equals < 0 ? TakeArgument(ref arguments) : argument[(equals + 1)..];
            if (isJoin && !NetworkAddress.TryParse(value, MultiplayerSession.DefaultPort, out commandLine.Match.HostToJoin))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --join needs the host's address, such as --join 192.168.1.20 or --join 192.168.1.20:36210."u8);
            }

            if (isNetworkDelay && !ReadNetworkDelay(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --network-delay needs a whole number of milliseconds from 0 to 400, such as --network-delay 100."u8);
            }

            if ((isRecordInput || isReplayInput) && value.IsEmpty)
            {
                return new Error(ErrorCode.NotParsed, "The command line's --record-input and --replay-input need a file, such as --record-input input.txt."u8);
            }

            if (isImageFolder && value.IsEmpty)
            {
                return new Error(ErrorCode.NotParsed, "The command line's --image-folder needs a folder, such as --image-folder images."u8);
            }

            if (isWorldFile && value.IsEmpty)
            {
                return new Error(ErrorCode.NotParsed, "The command line's --world-file needs a file, such as --world-file world.txt."u8);
            }

            if (isWorldFile)
            {
                commandLine.WorldFile = value;
            }

            if (isImageFolder)
            {
                commandLine.ImageFolder = value;
            }

            if (isImageInterval && !ReadImageInterval(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --image-interval needs a whole number of frames, 1 or more, such as --image-interval 60."u8);
            }

            if (isRecordInput)
            {
                commandLine.RecordInput = value;
            }

            if (isReplayInput)
            {
                commandLine.ReplayInput = value;
            }

            if (isFrameCount && !ReadFrameCount(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --frame-count needs a whole number of frames, 0 or more, such as --frame-count 600."u8);
            }

            if (isFrameTime && !ReadFrameTime(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --frame-time needs a number of seconds, 0 or more, such as --frame-time 0.0166667."u8);
            }

            if (isWorkerThreadCount && !ReadWorkerThreadCount(value, ref commandLine))
            {
                return Error.Create(ErrorCode.NotParsed, "The command line's --worker-thread-count needs a whole number of worker threads from 0 to {0}, such as --worker-thread-count 3."u8, Jobs.MaximumWorkerThreadCount);
            }
        }

        if (commandLine.Match.IsHosting && !commandLine.Match.HostToJoin.IsNone)
        {
            return new Error(ErrorCode.NotSupported, "A game can't --host and --join at once."u8);
        }

        return Result.Success;
    }

    private static ReadOnlySpan<byte> TakeArgument(scoped ref ReadOnlySpan<byte> arguments)
    {
        var end = arguments.IndexOf((byte)0);
        if (end < 0)
        {
            var last = arguments;
            arguments = default;
            return last;
        }

        var argument = arguments[..end];
        arguments = arguments[(end + 1)..];
        return argument;
    }

    private static bool ReadHost(
        bool hasPort,
        ReadOnlySpan<byte> value,
        ref AppCommandLine commandLine)
    {
        commandLine.Match.IsHosting = true;
        commandLine.Match.HostPort = MultiplayerSession.DefaultPort;
        if (!hasPort)
        {
            return true;
        }

        if (!Utf8.IsDigits(value) || value.IsEmpty || Utf8.ReadInteger(value, out long port) != value.Length || port is < 1 or > ushort.MaxValue)
        {
            return false;
        }

        commandLine.Match.HostPort = (ushort)port;
        return true;
    }

    private static bool ReadNetworkDelay(ReadOnlySpan<byte> value, ref AppCommandLine commandLine)
    {
        const int mostMilliseconds = 400;
        if (!Utf8.IsDigits(value) || value.IsEmpty || Utf8.ReadInteger(value, out long milliseconds) != value.Length || milliseconds > mostMilliseconds)
        {
            return false;
        }

        commandLine.Match.NetworkDelay = TimeSpan.FromMilliseconds(milliseconds);
        return true;
    }

    private static bool ReadFrameCount(ReadOnlySpan<byte> value, ref AppCommandLine commandLine)
    {
        if (!Utf8.IsDigits(value) || value.IsEmpty || Utf8.ReadInteger(value, out long count) != value.Length)
        {
            return false;
        }

        commandLine.HasFrameCount = true;
        commandLine.FrameCount = count;
        return true;
    }

    private static bool ReadWorkerThreadCount(ReadOnlySpan<byte> value, ref AppCommandLine commandLine)
    {
        if (!Utf8.IsDigits(value) || value.IsEmpty || Utf8.ReadInteger(value, out long count) != value.Length || count > Jobs.MaximumWorkerThreadCount)
        {
            return false;
        }

        commandLine.WorkerThreadCount = (int)count;
        return true;
    }

    private static bool ReadImageInterval(ReadOnlySpan<byte> value, ref AppCommandLine commandLine)
    {
        if (!Utf8.IsDigits(value) || value.IsEmpty || Utf8.ReadInteger(value, out long interval) != value.Length || interval < 1)
        {
            return false;
        }

        commandLine.HasImageInterval = true;
        commandLine.ImageInterval = interval;
        return true;
    }

    private static bool ReadFrameTime(ReadOnlySpan<byte> value, ref AppCommandLine commandLine)
    {
        if (!Strings.ReadSeconds(value, out var frameTime))
        {
            return false;
        }

        commandLine.HasFrameTime = true;
        commandLine.FrameTime = frameTime;
        return true;
    }
}
