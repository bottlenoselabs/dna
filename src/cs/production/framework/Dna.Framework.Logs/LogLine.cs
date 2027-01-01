// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class LogLine
{
    public const int MaximumLength = (2 * Log.MaximumMessageBytes) + MemoryCallSites.MaximumFileLength + 48;

    public static int Write(
        Span<byte> destination,
        LogLevel level,
        LocalTime time,
        StringSpan message,
        MemoryCallSite callSite)
    {
        if (callSite.IsKnown)
        {
            return Strings.Format(
                destination,
                "{0:HH:mm:ss.fff} {1} ({2}): {3}\n"u8,
                4,
                time,
                GetName(level),
                callSite,
                message,
                out _);
        }

        return Strings.Format(
            destination,
            "{0:HH:mm:ss.fff} {1}: {2}\n"u8,
            3,
            time,
            GetName(level),
            message,
            default,
            out _);
    }

    public static int IndentLaterLines(Span<byte> line, int length)
    {
        var laterLineCount = line[..(length - 1)].Count((byte)'\n');
        var end = length + laterLineCount;
        line[end - 1] = (byte)'\n';
        for (var i = length - 2; laterLineCount > 0; i--)
        {
            if (line[i] == (byte)'\n')
            {
                line[i + laterLineCount] = (byte)' ';
                laterLineCount--;
            }

            line[i + laterLineCount] = line[i];
        }

        return end;
    }

    private static StringSpan GetName(LogLevel level)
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
