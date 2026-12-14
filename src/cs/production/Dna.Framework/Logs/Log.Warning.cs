// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Log
{
    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(ReadOnlySpan<byte> message)
    {
        Write(LogLevel.Warning, message);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0>(
        ReadOnlySpan<byte> template,
        T0 value0)
        where T0 : IUtf8SpanFormattable, allows ref struct
    {
        Write(LogLevel.Warning, template, value0);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0, T1>(
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
    {
        Write(LogLevel.Warning, template, value0, value1);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0, T1, T2>(
        ReadOnlySpan<byte> template,
        T0 value0,
        T1 value1,
        T2 value2)
        where T0 : IUtf8SpanFormattable, allows ref struct
        where T1 : IUtf8SpanFormattable, allows ref struct
        where T2 : IUtf8SpanFormattable, allows ref struct
    {
        Write(LogLevel.Warning, template, value0, value1, value2);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0, T1, T2, T3>(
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
        Write(LogLevel.Warning, template, value0, value1, value2, value3);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0, T1, T2, T3, T4>(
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
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning<T0, T1, T2, T3, T4, T5>(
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
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4, value5);
    }
}
