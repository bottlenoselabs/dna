// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringUtf8
{
    private const int MaximumBytesPerCodePoint = 4;
    private const int ReplacementCodePoint = 0xFFFD;
    private const int FirstSupplementaryCodePoint = 0x10000;
    private const int HighSurrogateStart = 0xD800;
    private const int LowSurrogateStart = 0xDC00;

    public static int Write(
        ReadOnlySpan<byte> utf8,
        Span<byte> destination,
        out bool isWhole)
    {
        var length = Math.Min(utf8.Length, destination.Length);
        while (length > 0 && length < utf8.Length && (utf8[length] & 0xC0) == 0x80)
        {
            length--;
        }

        utf8[..length].CopyTo(destination);
        isWhole = length == utf8.Length;
        return length;
    }

    public static int Write(
        ReadOnlySpan<char> text,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> bytes = stackalloc byte[MaximumBytesPerCodePoint];
        var length = 0;
        var index = 0;
        while (index < text.Length)
        {
            var code = ReadCodePoint(text[index..], out var consumed);
            var count = WriteCodePoint(code, bytes);
            if (length + count > destination.Length)
            {
                isWhole = false;
                return length;
            }

            bytes[..count].CopyTo(destination[length..]);
            length += count;
            index += consumed;
        }

        isWhole = true;
        return length;
    }

    public static int Write(
        ReadOnlySpan<byte> utf8,
        Span<char> destination,
        out bool isWhole)
    {
        var length = 0;
        var index = 0;
        while (index < utf8.Length)
        {
            var code = ReadCodePoint(utf8[index..], out var consumed);
            var count = code >= FirstSupplementaryCodePoint ? 2 : 1;
            if (length + count > destination.Length)
            {
                isWhole = false;
                return length;
            }

            if (count == 1)
            {
                destination[length] = (char)code;
            }
            else
            {
                var offset = code - FirstSupplementaryCodePoint;
                destination[length] = (char)(HighSurrogateStart + (offset >> 10));
                destination[length + 1] = (char)(LowSurrogateStart + (offset & 0x3FF));
            }

            length += count;
            index += consumed;
        }

        isWhole = true;
        return length;
    }

    public static int Write(
        char character,
        Span<byte> destination,
        out bool isWhole)
    {
        return Write(new ReadOnlySpan<char>(in character), destination, out isWhole);
    }

    public static int Format(
        Span<byte> destination,
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        out bool isWhole)
    {
        return Format(destination, template, valueCount, value0, value1, value2, value3, default, default, out isWhole);
    }

    public static int Format(
        Span<byte> destination,
        ReadOnlySpan<byte> template,
        int valueCount,
        in StringFormatValue value0,
        in StringFormatValue value1,
        in StringFormatValue value2,
        in StringFormatValue value3,
        in StringFormatValue value4,
        in StringFormatValue value5,
        out bool isWhole)
    {
        var written = 0;
        var index = 0;
        isWhole = true;
        while (index < template.Length && isWhole)
        {
            var rest = template[index..];
            var isEscaped = rest.Length > 1 && rest[0] == rest[1] && rest[0] is (byte)'{' or (byte)'}';
            if (isEscaped)
            {
                written += Write(rest[..1], destination[written..], out isWhole);
                index += 2;
                continue;
            }

            if (rest[0] != '{')
            {
                var literalLength = rest[1..].IndexOfAny((byte)'{', (byte)'}') + 1;
                var literal = literalLength == 0 ? rest : rest[..literalLength];
                written += Write(literal, destination[written..], out isWhole);
                index += literal.Length;
                continue;
            }

            var end = rest.IndexOf((byte)'}');
            if (end < 0)
            {
                Checks.Fail("A template has a '{{' without a '}}': {0}"u8, template);
                break;
            }

            index += end + 1;
            var placeholder = rest[1..end];
            if (!TryReadPlaceholder(placeholder, valueCount, out var valueIndex, out var valueFormat))
            {
                Checks.Fail("A template has '{{{0}}}', but it was given {1} values: {2}"u8, placeholder, valueCount, template);
                continue;
            }

            var free = destination[written..];
            written += valueIndex switch
            {
                0 => value0.Write(free, valueFormat, out isWhole),
                1 => value1.Write(free, valueFormat, out isWhole),
                2 => value2.Write(free, valueFormat, out isWhole),
                3 => value3.Write(free, valueFormat, out isWhole),
                4 => value4.Write(free, valueFormat, out isWhole),
                _ => value5.Write(free, valueFormat, out isWhole),
            };
        }

        return written;
    }

    public static int ReadInteger(
        ReadOnlySpan<byte> utf8,
        out int value)
    {
        var length = ReadInteger(utf8, out long number);
        if (number is < int.MinValue or > int.MaxValue)
        {
            value = 0;
            return 0;
        }

        value = (int)number;
        return length;
    }

    public static int ReadInteger(
        ReadOnlySpan<byte> utf8,
        out long value)
    {
        value = 0;
        var isNegative = !utf8.IsEmpty && utf8[0] == (byte)'-';
        var index = !utf8.IsEmpty && (isNegative || utf8[0] == (byte)'+') ? 1 : 0;
        var start = index;
        var limit = isNegative ? (ulong)long.MaxValue + 1 : long.MaxValue;
        ulong magnitude = 0;
        while (index < utf8.Length && (uint)(utf8[index] - '0') <= 9)
        {
            var digit = (uint)(utf8[index] - '0');
            if (magnitude > (limit - digit) / 10)
            {
                return 0;
            }

            magnitude = (magnitude * 10) + digit;
            index++;
        }

        if (index == start)
        {
            return 0;
        }

        value = isNegative ? (long)(0 - magnitude) : (long)magnitude;
        return index;
    }

    public static ulong GetHash(ReadOnlySpan<byte> utf8)
    {
        var hash = 0xCBF29CE484222325;
        for (var i = 0; i < utf8.Length; i++)
        {
            hash = (hash ^ utf8[i]) * 0x00000100000001B3;
        }

        return hash;
    }

    private static bool TryReadPlaceholder(
        ReadOnlySpan<byte> placeholder,
        int valueCount,
        out int valueIndex,
        out ReadOnlySpan<byte> format)
    {
        var colon = placeholder.IndexOf((byte)':');
        var digits = colon < 0 ? placeholder : placeholder[..colon];
        format = colon < 0 ? default : placeholder[(colon + 1)..];
        valueIndex = 0;
        if (digits.Length != 1 || digits[0] is < (byte)'0' or > (byte)'9')
        {
            return false;
        }

        valueIndex = digits[0] - '0';
        return valueIndex < valueCount;
    }

    private static int ReadCodePoint(
        ReadOnlySpan<char> text,
        out int consumed)
    {
        consumed = 1;
        var first = text[0];
        if (!char.IsSurrogate(first))
        {
            return first;
        }

        if (!char.IsHighSurrogate(first) || text.Length < 2 || !char.IsLowSurrogate(text[1]))
        {
            return ReplacementCodePoint;
        }

        consumed = 2;
        return FirstSupplementaryCodePoint + ((first - HighSurrogateStart) << 10) + (text[1] - LowSurrogateStart);
    }

    private static int ReadCodePoint(
        ReadOnlySpan<byte> utf8,
        out int consumed)
    {
        consumed = 1;
        var lead = utf8[0];
        if (lead < 0x80)
        {
            return lead;
        }

        int count;
        int code;
        var lowest = 0x80;
        var highest = 0xBF;
        if (lead is >= 0xC2 and <= 0xDF)
        {
            count = 2;
            code = lead & 0x1F;
        }
        else if (lead is >= 0xE0 and <= 0xEF)
        {
            count = 3;
            code = lead & 0x0F;
            lowest = lead == 0xE0 ? 0xA0 : lowest;
            highest = lead == 0xED ? 0x9F : highest;
        }
        else if (lead is >= 0xF0 and <= 0xF4)
        {
            count = 4;
            code = lead & 0x07;
            lowest = lead == 0xF0 ? 0x90 : lowest;
            highest = lead == 0xF4 ? 0x8F : highest;
        }
        else
        {
            return ReplacementCodePoint;
        }

        for (var i = 1; i < count; i++)
        {
            if (i >= utf8.Length || utf8[i] < lowest || utf8[i] > highest)
            {
                return ReplacementCodePoint;
            }

            code = (code << 6) | (utf8[i] & 0x3F);
            lowest = 0x80;
            highest = 0xBF;
            consumed = i + 1;
        }

        return code;
    }

    private static int WriteCodePoint(
        int code,
        Span<byte> destination)
    {
        if (code < 0x80)
        {
            destination[0] = (byte)code;
            return 1;
        }

        if (code < 0x800)
        {
            destination[0] = (byte)(0xC0 | (code >> 6));
            destination[1] = (byte)(0x80 | (code & 0x3F));
            return 2;
        }

        if (code < FirstSupplementaryCodePoint)
        {
            destination[0] = (byte)(0xE0 | (code >> 12));
            destination[1] = (byte)(0x80 | ((code >> 6) & 0x3F));
            destination[2] = (byte)(0x80 | (code & 0x3F));
            return 3;
        }

        destination[0] = (byte)(0xF0 | (code >> 18));
        destination[1] = (byte)(0x80 | ((code >> 12) & 0x3F));
        destination[2] = (byte)(0x80 | ((code >> 6) & 0x3F));
        destination[3] = (byte)(0x80 | (code & 0x3F));
        return 4;
    }
}
