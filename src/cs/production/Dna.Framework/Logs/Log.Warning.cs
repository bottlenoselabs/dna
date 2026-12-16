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
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        Write(LogLevel.Warning, template, value0);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1)
    {
        Write(LogLevel.Warning, template, value0, value1);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2)
    {
        Write(LogLevel.Warning, template, value0, value1, value2);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4, value5);
    }
}
