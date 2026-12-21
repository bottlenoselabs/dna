// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal ref struct GameCommandLine
{
    public bool IsWithoutWindow;
    public bool AreBudgetsHard;
    public bool HasFrameTime;
    public TimeSpan FrameTime;
    public bool HasFrameCount;
    public long FrameCount;
    public ReadOnlySpan<byte> RecordInput;
    public ReadOnlySpan<byte> ReplayInput;
    public ReadOnlySpan<byte> PictureFolder;
    public bool HasPictureInterval;
    public long PictureInterval;

    public static Result Read(ReadOnlySpan<byte> arguments, out GameCommandLine commandLine)
    {
        commandLine = default;
        while (!arguments.IsEmpty)
        {
            var argument = TakeArgument(ref arguments);
            var equals = argument.IndexOf((byte)'=');
            var name = equals < 0 ? argument : argument[..equals];
            if (name.SequenceEqual("--no-window"u8))
            {
                commandLine.IsWithoutWindow = true;
                continue;
            }

            if (name.SequenceEqual("--hard-budgets"u8))
            {
                commandLine.AreBudgetsHard = true;
                continue;
            }

            var isFrameCount = name.SequenceEqual("--frame-count"u8);
            var isFrameTime = name.SequenceEqual("--frame-time"u8);
            var isRecordInput = name.SequenceEqual("--record-input"u8);
            var isReplayInput = name.SequenceEqual("--replay-input"u8);
            var isPictureFolder = name.SequenceEqual("--picture-folder"u8);
            var isPictureInterval = name.SequenceEqual("--picture-interval"u8);
            if (!isFrameCount && !isFrameTime && !isRecordInput && !isReplayInput && !isPictureFolder && !isPictureInterval)
            {
                continue;
            }

            var value = equals < 0 ? TakeArgument(ref arguments) : argument[(equals + 1)..];
            if ((isRecordInput || isReplayInput) && value.IsEmpty)
            {
                return new Error(ErrorCode.NotParsed, "The command line's --record-input and --replay-input need a file, such as --record-input input.txt."u8);
            }

            if (isPictureFolder && value.IsEmpty)
            {
                return new Error(ErrorCode.NotParsed, "The command line's --picture-folder needs a folder, such as --picture-folder pictures."u8);
            }

            if (isPictureFolder)
            {
                commandLine.PictureFolder = value;
            }

            if (isPictureInterval && !ReadPictureInterval(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --picture-interval needs a whole number of frames, 1 or more, such as --picture-interval 60."u8);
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

    private static bool ReadFrameCount(ReadOnlySpan<byte> value, ref GameCommandLine commandLine)
    {
        if (!IsDigits(value) || value.IsEmpty || StringUtf8.ReadInteger(value, out long count) != value.Length)
        {
            return false;
        }

        commandLine.HasFrameCount = true;
        commandLine.FrameCount = count;
        return true;
    }

    private static bool ReadPictureInterval(ReadOnlySpan<byte> value, ref GameCommandLine commandLine)
    {
        if (!IsDigits(value) || value.IsEmpty || StringUtf8.ReadInteger(value, out long interval) != value.Length || interval < 1)
        {
            return false;
        }

        commandLine.HasPictureInterval = true;
        commandLine.PictureInterval = interval;
        return true;
    }

    private static bool ReadFrameTime(ReadOnlySpan<byte> value, ref GameCommandLine commandLine)
    {
        if (!StringUtf8.ReadSeconds(value, out var frameTime))
        {
            return false;
        }

        commandLine.HasFrameTime = true;
        commandLine.FrameTime = frameTime;
        return true;
    }

    private static bool IsDigits(ReadOnlySpan<byte> text)
    {
        foreach (var character in text)
        {
            if ((uint)(character - '0') > 9)
            {
                return false;
            }
        }

        return true;
    }
}
