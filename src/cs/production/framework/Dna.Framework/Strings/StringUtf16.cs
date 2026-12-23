// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class StringUtf16
{
    private const int HighSurrogateStart = 0xD800;
    private const int LowSurrogateStart = 0xDC00;

    public static int Write(
        ReadOnlySpan<byte> utf8,
        Span<char> destination,
        out bool isWhole)
    {
        var length = 0;
        var index = 0;
        while (index < utf8.Length)
        {
            var code = StringUtf8.ReadCodePoint(utf8[index..], out var consumed);
            var count = code >= StringUtf8.FirstSupplementaryCodePoint ? 2 : 1;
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
                var offset = code - StringUtf8.FirstSupplementaryCodePoint;
                destination[length] = (char)(HighSurrogateStart + (offset >> 10));
                destination[length + 1] = (char)(LowSurrogateStart + (offset & 0x3FF));
            }

            length += count;
            index += consumed;
        }

        isWhole = true;
        return length;
    }

    public static int ReadCodePoint(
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
            return StringUtf8.ReplacementCodePoint;
        }

        consumed = 2;
        return StringUtf8.FirstSupplementaryCodePoint + ((first - HighSurrogateStart) << 10) + (text[1] - LowSurrogateStart);
    }
}
