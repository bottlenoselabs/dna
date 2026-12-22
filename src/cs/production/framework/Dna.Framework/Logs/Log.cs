// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Log
{
    public const int MaximumMessageBytes = 4096;

    private static ReadOnlySpan<byte> Ellipsis => "…"u8;

    private static StringFormatValue NoValue => default;

    public static LogLevel MinimumLevel { get; set; }

    internal static delegate*<LogLevel, ReadOnlySpan<byte>, void> Writer { get; set; }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> message,
        LogCallSite callSite = default)
    {
        if (level < MinimumLevel && level != LogLevel.Critical)
        {
            return;
        }

        var time = DateTime.Now;
        Keep(level, time, message, callSite.Place.Id);
        var writer = Writer;
        if (writer != null)
        {
            unsafe
            {
                writer(level, message);
            }
            return;
        }

        Span<byte> line = stackalloc byte[LogLine.MaximumLength];
        var length = LogLine.Write(line, level, time, message);
        Terminal.Write(line[..length]);
    }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        LogCallSite callSite = default)
    {
        Write(level, template, 1, value0, NoValue, NoValue, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        LogCallSite callSite = default)
    {
        Write(level, template, 2, value0, value1, NoValue, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        LogCallSite callSite = default)
    {
        Write(level, template, 3, value0, value1, value2, NoValue, NoValue, NoValue, callSite);
    }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> template,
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
        ReadOnlySpan<byte> template,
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
        ReadOnlySpan<byte> template,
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
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5,
        LogCallSite callSite)
    {
        if (level < MinimumLevel && level != LogLevel.Critical)
        {
            return;
        }

        Span<byte> message = stackalloc byte[MaximumMessageBytes];
        var length = StringUtf8.Format(message, template, valueCount, value0, value1, value2, value3, value4, value5, out var isWhole);
        if (!isWhole)
        {
            length = StringUtf8.Write(message[..length], message[..(MaximumMessageBytes - Ellipsis.Length)], out _);
            Ellipsis.CopyTo(message[length..]);
            length += Ellipsis.Length;
        }

        Write(level, message[..length], callSite);
    }
}
