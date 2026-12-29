// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal static class RawJson
{
    public static bool TryFindProperty(
        ReadOnlySpan<byte> raw,
        ReadOnlySpan<byte> quotedName,
        byte valueStart,
        out int start,
        out int end)
    {
        start = 0;
        end = 0;
        var depth = 0;
        var lastEnd = 0;
        var i = 0;
        while (i < raw.Length)
        {
            var tokenStart = i;
            i = raw[i] == '"' ? FindStringEnd(raw, i) : i + 1;
            var token = raw[tokenStart..i];
            var next = SkipSpaces(raw, i);
            var isName = next < raw.Length && raw[next] == ':';
            if (depth == 1 && isName && token.SequenceEqual(quotedName))
            {
                start = SkipSpaces(raw, next + 1);
                end = start < raw.Length && raw[start] == valueStart ? FindValueEnd(raw, start) : 0;
                return end > start;
            }

            depth += GetDepthChange(token[0]);
            if (depth == 0 && token[0] == '}')
            {
                start = lastEnd;
                end = lastEnd;
                return true;
            }

            lastEnd = IsSpace(token[0]) ? lastEnd : i;
        }

        return false;
    }

    public static bool WriteText(StringSpan value, StringBuilder text)
    {
        return text.Append("\""u8) && WriteCharacters(value.AsUtf8(), text) && text.Append("\""u8);
    }

    public static bool WriteCharacters(ReadOnlySpan<byte> characters, StringBuilder text)
    {
        var isWhole = true;
        var rest = characters;
        while (!rest.IsEmpty)
        {
            var plainBytes = 0;
            while (plainBytes < rest.Length && rest[plainBytes] >= ' ' && rest[plainBytes] != '"' && rest[plainBytes] != '\\')
            {
                plainBytes++;
            }

            isWhole &= text.Append(rest[..plainBytes]);
            rest = rest[plainBytes..];
            if (rest.IsEmpty)
            {
                break;
            }

            isWhole &= text.Append("\\u"u8) && text.Append((int)rest[0], "x4"u8);
            rest = rest[1..];
        }

        return isWhole;
    }

    private static int FindValueEnd(ReadOnlySpan<byte> raw, int start)
    {
        var depth = 0;
        var i = start;
        while (i < raw.Length)
        {
            depth += GetDepthChange(raw[i]);
            i = raw[i] == '"' ? FindStringEnd(raw, i) : i + 1;
            if (depth == 0)
            {
                return i;
            }
        }

        return 0;
    }

    private static int FindStringEnd(ReadOnlySpan<byte> raw, int start)
    {
        var i = start + 1;
        while (i < raw.Length && raw[i] != '"')
        {
            i += raw[i] == '\\' ? 2 : 1;
        }

        return Math.Min(i + 1, raw.Length);
    }

    private static int GetDepthChange(byte character)
    {
        return character switch
        {
            (byte)'{' or (byte)'[' => 1,
            (byte)'}' or (byte)']' => -1,
            _ => 0
        };
    }

    private static int SkipSpaces(ReadOnlySpan<byte> raw, int start)
    {
        var i = start;
        while (i < raw.Length && IsSpace(raw[i]))
        {
            i++;
        }

        return i;
    }

    private static bool IsSpace(byte character)
    {
        return character is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n';
    }
}
