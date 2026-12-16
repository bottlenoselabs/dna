// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers;
using System.Text.Unicode;

namespace bottlenoselabs.Dna.Framework;

internal static class StringUtf8
{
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
        var status = Utf8.FromUtf16(text, destination, out _, out var length);
        isWhole = status == OperationStatus.Done;
        return length;
    }

    public static int Write(
        ReadOnlySpan<byte> utf8,
        Span<char> destination,
        out bool isWhole)
    {
        var status = Utf8.ToUtf16(utf8, destination, out _, out var length);
        isWhole = status == OperationStatus.Done;
        return length;
    }

    public static int Write(
        char character,
        Span<byte> destination,
        out bool isWhole)
    {
        var code = char.IsSurrogate(character) ? '�' : character;
        Span<byte> bytes = stackalloc byte[3];
        var length = 0;
        if (code < 0x80)
        {
            bytes[length++] = (byte)code;
        }
        else if (code < 0x800)
        {
            bytes[length++] = (byte)(0xC0 | (code >> 6));
            bytes[length++] = (byte)(0x80 | (code & 0x3F));
        }
        else
        {
            bytes[length++] = (byte)(0xE0 | (code >> 12));
            bytes[length++] = (byte)(0x80 | ((code >> 6) & 0x3F));
            bytes[length++] = (byte)(0x80 | (code & 0x3F));
        }

        return Write(bytes[..length], destination, out isWhole);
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
}
