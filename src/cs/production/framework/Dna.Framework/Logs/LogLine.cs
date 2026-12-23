// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class LogLine
{
    public const int MaximumLength = Log.MaximumMessageBytes + 32;

    public static int Write(
        Span<byte> destination,
        LogLevel level,
        DateTime time,
        ReadOnlySpan<byte> message)
    {
        return StringFormat.Write(
            destination,
            "{0:HH:mm:ss.fff} {1}: {2}\n"u8,
            3,
            time,
            GetName(level),
            message,
            default,
            out _);
    }

    private static ReadOnlySpan<byte> GetName(LogLevel level)
    {
        return level switch
        {
            LogLevel.Debug => "dbug"u8,
            LogLevel.Info => "info"u8,
            LogLevel.Warning => "warn"u8,
            LogLevel.Error => "fail"u8,
            LogLevel.None => default,
            _ => default
        };
    }
}
