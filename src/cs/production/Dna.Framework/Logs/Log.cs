// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static partial class Log
{
    internal const int MaximumLength = 4096;

    private static ReadOnlySpan<byte> Ellipsis => "…"u8;

    private static StringNoValue NoValue => default;

    public static LogLevel MinimumLevel { get; set; }

    internal static delegate*<LogLevel, ReadOnlySpan<byte>, void> Writer { get; set; }

    internal static void Write(
        LogLevel level,
        ReadOnlySpan<byte> message)
    {
        unsafe
        {
            if (level < MinimumLevel && level != LogLevel.Critical)
            {
                return;
            }

            var writer = Writer;
            if (writer != null)
            {
                writer(level, message);
                return;
            }

            Span<byte> line = stackalloc byte[LogLine.MaximumLength];
            var length = LogLine.Write(line, level, DateTime.Now, message);
            Terminal.Write(line[..length]);
        }
    }

    internal static void Write<T0>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0)
        where T0 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 1, value0, NoValue, NoValue, NoValue, NoValue, NoValue);
    }

    internal static void Write<T0, T1>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 2, value0, value1, NoValue, NoValue, NoValue, NoValue);
    }

    internal static void Write<T0, T1, T2>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 3, value0, value1, value2, NoValue, NoValue, NoValue);
    }

    internal static void Write<T0, T1, T2, T3>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
        where T3 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 4, value0, value1, value2, value3, NoValue, NoValue);
    }

    internal static void Write<T0, T1, T2, T3, T4>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3,
        T4 value4)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
        where T3 : IUtf8SpanFormattable, allows ref struct
        where T4 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 5, value0, value1, value2, value3, value4, NoValue);
    }

    internal static void Write<T0, T1, T2, T3, T4, T5>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3,
        T4 value4,
        T5 value5)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
        where T3 : IUtf8SpanFormattable, allows ref struct
        where T4 : IUtf8SpanFormattable, allows ref struct
        where T5 : IUtf8SpanFormattable, allows ref struct
    {
        Write(level, template, 6, value0, value1, value2, value3, value4, value5);
    }

    private static void Write<T0, T1, T2, T3, T4, T5>(
        LogLevel level,
        ReadOnlySpan<byte> template,
        int valueCount,
        T0 value0,
        T1 value1,
        T2 value2,
        T3 value3,
        T4 value4,
        T5 value5)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
        where T3 : IUtf8SpanFormattable, allows ref struct
        where T4 : IUtf8SpanFormattable, allows ref struct
        where T5 : IUtf8SpanFormattable, allows ref struct
    {
        if (level < MinimumLevel && level != LogLevel.Critical)
        {
            return;
        }

        Span<byte> message = stackalloc byte[MaximumLength];
        var length = StringUtf8.Format(message, template, valueCount, value0, value1, value2, value3, value4, value5, out var isWhole);
        if (!isWhole)
        {
            length = StringUtf8.Write(message[..length], message[..(MaximumLength - Ellipsis.Length)], out _);
            Ellipsis.CopyTo(message[length..]);
            length += Ellipsis.Length;
        }

        Write(level, message[..length]);
    }
}
