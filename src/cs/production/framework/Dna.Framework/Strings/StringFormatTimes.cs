// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringFormatTimes
{
    private const int MaximumFormatLength = 64;
    private const int MaximumLength = 2048;
    private const int MaximumFractionDigits = 7;

    private static ReadOnlySpan<byte> DefaultTimeFormat => "yyyy-MM-dd HH:mm:ss"u8;

    public static int WriteTime(
        DateTime time,
        ReadOnlySpan<byte> format,
        Span<byte> destination,
        out bool isWhole)
    {
        if (format.IsEmpty)
        {
            format = DefaultTimeFormat;
        }

        if (format.Length > MaximumFormatLength)
        {
            return WriteUnknownFormat(format, out isWhole);
        }

        Span<byte> text = stackalloc byte[MaximumLength];
        var length = 0;
        var index = 0;
        while (index < format.Length)
        {
            var letter = format[index];
            var count = CountRepeats(format[index..]);
            index += count;
            var hour12 = time.Hour % 12 == 0 ? 12 : time.Hour % 12;
            var written = letter switch
            {
                (byte)'y' => WriteNumber(count <= 2 ? time.Year % 100 : time.Year, count, text[length..]),
                (byte)'M' => WriteNumber(time.Month, count, text[length..]),
                (byte)'d' => WriteNumber(time.Day, count, text[length..]),
                (byte)'H' => WriteNumber(time.Hour, count, text[length..]),
                (byte)'h' => WriteNumber(hour12, count, text[length..]),
                (byte)'m' => WriteNumber(time.Minute, count, text[length..]),
                (byte)'s' => WriteNumber(time.Second, count, text[length..]),
                (byte)'f' => WriteFraction(time.Ticks % TimeSpan.TicksPerSecond, count, text[length..]),
                _ => WriteLiteral(letter, count, text[length..])
            };
            if (written < 0)
            {
                return WriteUnknownFormat(format, out isWhole);
            }

            length += written;
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    public static int WriteDuration(
        TimeSpan duration,
        ReadOnlySpan<byte> format,
        Span<byte> destination,
        out bool isWhole)
    {
        if (format.IsEmpty)
        {
            return WriteDefaultDuration(duration, destination, out isWhole);
        }

        if (format.Length > MaximumFormatLength)
        {
            return WriteUnknownFormat(format, out isWhole);
        }

        Span<byte> text = stackalloc byte[MaximumLength];
        var length = 0;
        var index = 0;
        var ticks = Math.Abs(duration.Ticks);
        while (index < format.Length)
        {
            var letter = format[index];
            var count = CountRepeats(format[index..]);
            index += count;
            var written = letter switch
            {
                (byte)'d' => WriteNumber(ticks / TimeSpan.TicksPerDay, count, text[length..]),
                (byte)'h' or (byte)'H' => WriteNumber(ticks / TimeSpan.TicksPerHour % 24, count, text[length..]),
                (byte)'m' => WriteNumber(ticks / TimeSpan.TicksPerMinute % 60, count, text[length..]),
                (byte)'s' => WriteNumber(ticks / TimeSpan.TicksPerSecond % 60, count, text[length..]),
                (byte)'f' => WriteFraction(ticks % TimeSpan.TicksPerSecond, count, text[length..]),
                _ => WriteLiteral(letter, count, text[length..])
            };
            if (written < 0)
            {
                return WriteUnknownFormat(format, out isWhole);
            }

            length += written;
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    private static int WriteDefaultDuration(
        TimeSpan duration,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> text = stackalloc byte[64];
        var length = 0;
        var ticks = duration.Ticks;
        if (ticks < 0)
        {
            text[length++] = (byte)'-';
        }

        var magnitude = ticks < 0 ? (ulong)-(ticks + 1) + 1 : (ulong)ticks;
        var days = magnitude / TimeSpan.TicksPerDay;
        if (days > 0)
        {
            length += WriteNumber((long)days, 1, text[length..]);
            text[length++] = (byte)'.';
        }

        length += WriteNumber((long)(magnitude / TimeSpan.TicksPerHour % 24), 2, text[length..]);
        text[length++] = (byte)':';
        length += WriteNumber((long)(magnitude / TimeSpan.TicksPerMinute % 60), 2, text[length..]);
        text[length++] = (byte)':';
        length += WriteNumber((long)(magnitude / TimeSpan.TicksPerSecond % 60), 2, text[length..]);
        var fraction = (long)(magnitude % TimeSpan.TicksPerSecond);
        if (fraction > 0)
        {
            text[length++] = (byte)'.';
            length += WriteFraction(fraction, MaximumFractionDigits, text[length..]);
        }

        return StringUtf8.Write(text[..length], destination, out isWhole);
    }

    private static int CountRepeats(ReadOnlySpan<byte> format)
    {
        var count = 1;
        while (count < format.Length && format[count] == format[0])
        {
            count++;
        }

        return count;
    }

    private static int WriteNumber(
        long value,
        int minimumDigits,
        Span<byte> destination)
    {
        Span<byte> digits = stackalloc byte[20];
        var count = 0;
        do
        {
            digits[count++] = (byte)('0' + (value % 10));
            value /= 10;
        }
        while (value > 0);

        var length = 0;
        for (var i = count; i < minimumDigits; i++)
        {
            destination[length++] = (byte)'0';
        }

        for (var i = count - 1; i >= 0; i--)
        {
            destination[length++] = digits[i];
        }

        return length;
    }

    private static int WriteFraction(
        long ticks,
        int digits,
        Span<byte> destination)
    {
        if (digits > MaximumFractionDigits)
        {
            return -1;
        }

        for (var i = digits; i < MaximumFractionDigits; i++)
        {
            ticks /= 10;
        }

        return WriteNumber(ticks, digits, destination);
    }

    private static int WriteLiteral(
        byte letter,
        int count,
        Span<byte> destination)
    {
        destination[..count].Fill(letter);
        return count;
    }

    private static int WriteUnknownFormat(
        ReadOnlySpan<byte> format,
        out bool isWhole)
    {
        StringChecks.Fail("A time was given the format '{0}', which DNA doesn't know."u8, 1, new StringFormatValue(format));
        isWhole = true;
        return 0;
    }
}
