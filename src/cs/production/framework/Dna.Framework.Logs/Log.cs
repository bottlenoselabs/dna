// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Log
{
    public const int MaximumMessageBytes = 4096;

    private static StringFormatValue NoValue => default;

    public static LogLevel MinimumLevel { get; set; }

    internal static delegate*<LogLevel, StringSpan, void> Writer { get; set; }

    internal static bool IsReadByAProgram
    {
        get => State.IsReadByAProgram;
        set => State.IsReadByAProgram = value;
    }

    internal static void Write(
        LogLevel level,
        StringSpan message,
        LogCallSite callSite = default)
    {
        if (level < MinimumLevel)
        {
            return;
        }

        var time = LocalTime.Now;
        Keep(level, time, message, callSite.Place.Id);
        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var isReadByAProgram = IsReadByAProgram;
        var length = LogLine.Write(
            line,
            level,
            time,
            message,
            isReadByAProgram ? callSite.Place : default);
        if (isReadByAProgram)
        {
            length = LogLine.IndentLaterLines(line, length);
        }

        if (Process.LogFile != 0)
        {
            WriteFile(line[..length]);
        }

        var writer = Writer;
        if (writer != null)
        {
            unsafe
            {
                writer(level, message);
            }
            return;
        }

        Process.WriteStandardError(line[..length]);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        LogCallSite callSite = default)
    {
        Write(level, template, 1, value0, NoValue, NoValue, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        LogCallSite callSite = default)
    {
        Write(level, template, 2, value0, value1, NoValue, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        LogCallSite callSite = default)
    {
        Write(level, template, 3, value0, value1, value2, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        LogCallSite callSite = default)
    {
        Write(level, template, 4, value0, value1, value2, value3, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        LogCallSite callSite = default)
    {
        Write(level, template, 5, value0, value1, value2, value3, value4, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        StringSpan template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5,
        LogCallSite callSite = default)
    {
        Write(level, template, 6, value0, value1, value2, value3, value4, value5, callSite);
    }

    private static void Write(
        LogLevel level,
        StringSpan template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5,
        LogCallSite callSite)
    {
        if (level < MinimumLevel)
        {
            return;
        }

        Span<byte> message = stackalloc byte[MaximumMessageBytes];
        var length = StringMessage.Format(message, template, valueCount, value0, value1, value2, value3, value4, value5);
        Write(level, message[..length], callSite);
    }
}
