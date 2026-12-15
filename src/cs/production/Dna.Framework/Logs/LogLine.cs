// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class LogLine
{
    public const int MaximumLength = Log.MaximumLength + 32;

    public static int Write(
        Span<byte> destination,
        LogLevel level,
        DateTime time,
        ReadOnlySpan<byte> message)
    {
        return StringUtf8.Format(
            destination,
            "{0:HH:mm:ss.fff} {1}: {2}\n"u8,
            3,
            time,
            new StringFormatValue(GetName(level)),
            new StringFormatValue(message),
            default(StringNoValue),
            out _);
    }

    private static ReadOnlySpan<byte> GetName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Debug => "debug"u8,
            LogLevel.Info => "info"u8,
            LogLevel.Warning => "warning"u8,
            LogLevel.Error => "error"u8,
            LogLevel.Critical => "critical"u8,
            LogLevel.None => default,
            _ => default
        };
    }
}
