// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Log
{
    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(ReadOnlySpan<byte> message, LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, message, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, value1, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4, callSite);
    }

    [Conditional("DNA_LOG_WARNING")]
    public static void Warning(
        ReadOnlySpan<byte> template,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5,
        LogCallSite callSite = default)
    {
        Write(LogLevel.Warning, template, value0, value1, value2, value3, value4, value5, callSite);
    }
}
