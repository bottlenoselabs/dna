// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GameCommandLine
{
    private const long MaximumSeconds = (long.MaxValue / TimeSpan.TicksPerSecond) - 1;

    public bool IsWithoutWindow;
    public bool HasFrameTime;
    public TimeSpan FrameTime;
    public bool HasFrameCount;
    public long FrameCount;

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

            var isFrameCount = name.SequenceEqual("--frames"u8);
            var isFrameTime = name.SequenceEqual("--frame-time"u8);
            if (!isFrameCount && !isFrameTime)
            {
                continue;
            }

            var value = equals < 0 ? TakeArgument(ref arguments) : argument[(equals + 1)..];
            if (isFrameCount && !ReadFrameCount(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --frames needs a whole number of frames, 0 or more, such as --frames 600."u8);
            }

            if (isFrameTime && !ReadFrameTime(value, ref commandLine))
            {
                return new Error(ErrorCode.NotParsed, "The command line's --frame-time needs a number of seconds, 0 or more, such as --frame-time 0.0166667."u8);
            }
        }

        return Result.Success;
    }

    private static ReadOnlySpan<byte> TakeArgument(ref ReadOnlySpan<byte> arguments)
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

    private static bool ReadFrameTime(ReadOnlySpan<byte> value, ref GameCommandLine commandLine)
    {
        var point = value.IndexOf((byte)'.');
        var whole = point < 0 ? value : value[..point];
        var fraction = point < 0 ? default : value[(point + 1)..];
        if ((whole.IsEmpty && fraction.IsEmpty) || !IsDigits(whole) || !IsDigits(fraction))
        {
            return false;
        }

        long seconds = 0;
        if (!whole.IsEmpty && (StringUtf8.ReadInteger(whole, out seconds) != whole.Length || seconds > MaximumSeconds))
        {
            return false;
        }

        long fractionTicks = 0;
        var scale = TimeSpan.TicksPerSecond;
        foreach (var digit in fraction)
        {
            scale /= 10;
            fractionTicks += (digit - '0') * scale;
        }

        commandLine.HasFrameTime = true;
        commandLine.FrameTime = new TimeSpan((seconds * TimeSpan.TicksPerSecond) + fractionTicks);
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
