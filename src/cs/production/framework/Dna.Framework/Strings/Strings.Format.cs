// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static partial class Strings
{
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
                written += StringUtf8.Write(rest[..1], destination[written..], out isWhole);
                index += 2;
                continue;
            }

            if (rest[0] != '{')
            {
                var literalLength = rest[1..].IndexOfAny((byte)'{', (byte)'}') + 1;
                var literal = literalLength == 0 ? rest : rest[..literalLength];
                written += StringUtf8.Write(literal, destination[written..], out isWhole);
                index += literal.Length;
                continue;
            }

            var end = rest.IndexOf((byte)'}');
            if (end < 0)
            {
                StringChecks.Fail("A template has a '{{' without a '}}': {0}"u8, 1, template);
                break;
            }

            index += end + 1;
            var placeholder = rest[1..end];
            if (!TryReadPlaceholder(placeholder, valueCount, out var valueIndex, out var valueFormat))
            {
                StringChecks.Fail("A template has '{{{0}}}', but it was given {1} values: {2}"u8, 3, placeholder, valueCount, template);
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
