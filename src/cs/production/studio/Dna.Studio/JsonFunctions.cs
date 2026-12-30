// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class JsonFunctions
{
    private const int EscapedCodeUnitLength = 4;
    private const int ReplacementCharacter = 0xFFFD;

    public static ReadOnlySpan<byte> FindText(
        ReadOnlySpan<byte> json,
        ReadOnlySpan<byte> objectName,
        ReadOnlySpan<byte> name)
    {
        var depth = 0;
        var objectDepth = objectName.IsEmpty ? 1 : 0;
        var i = 0;
        while (i < json.Length)
        {
            var character = json[i];
            if (character != '"')
            {
                var change = GetDepthChange(character);
                depth += change;
                objectDepth = change < 0 && depth < objectDepth ? 0 : objectDepth;
                i++;
                continue;
            }

            var end = FindTextEnd(json, i + 1);
            var text = json[(i + 1)..end];
            var valueStart = SkipColon(json, end + 1);
            i = end + 1;
            if (valueStart >= json.Length || valueStart == end + 1)
            {
                continue;
            }

            i = valueStart;
            if (json[valueStart] == '{' && text.SequenceEqual(objectName))
            {
                objectDepth = depth + 1;
            }
            else if (json[valueStart] == '"' && depth == objectDepth && text.SequenceEqual(name))
            {
                return json[(valueStart + 1)..FindTextEnd(json, valueStart + 1)];
            }
            else if (json[valueStart] == '"')
            {
                i = FindTextEnd(json, valueStart + 1) + 1;
            }
        }

        return default;
    }

    public static void AppendEscaped(StringBounded json, StringSpan text)
    {
        var rest = text.AsUtf8();
        while (!rest.IsEmpty)
        {
            var plainLength = 0;
            while (plainLength < rest.Length && !IsEscaped(rest[plainLength]))
            {
                plainLength++;
            }

            _ = json.Append(rest[..plainLength]);
            rest = rest[plainLength..];
            if (rest.IsEmpty)
            {
                return;
            }

            if (rest[0] is (byte)'"' or (byte)'\\')
            {
                _ = json.Append("\\"u8);
                _ = json.Append(rest[..1]);
            }
            else
            {
                _ = json.AppendFormat("\\u{0:x4}"u8, rest[0]);
            }

            rest = rest[1..];
        }
    }

    public static bool AppendUnescaped(StringBounded text, ReadOnlySpan<byte> escapedText)
    {
        var rest = escapedText;
        Span<byte> character = stackalloc byte[4];
        while (!rest.IsEmpty)
        {
            var plainLength = rest.IndexOf((byte)'\\');
            var plain = plainLength < 0 ? rest : rest[..plainLength];
            if (!TryAppend(text, plain))
            {
                return false;
            }

            rest = rest[plain.Length..];
            if (rest.IsEmpty)
            {
                break;
            }

            var length = WriteUtf8(TakeEscaped(ref rest), character);
            if (!TryAppend(text, character[..length]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryAppend(StringBounded text, ReadOnlySpan<byte> utf8)
    {
        var room = text.Capacity - text.Length;
        if (utf8.Length <= room)
        {
            return text.Append(utf8);
        }

        while (room > 0 && (utf8[room] & 0xC0) == 0x80)
        {
            room--;
        }

        _ = text.Append(utf8[..room]);
        return false;
    }

    private static int TakeEscaped(ref ReadOnlySpan<byte> rest)
    {
        var kind = rest.Length > 1 ? rest[1] : (byte)0;
        if (kind != 'u')
        {
            rest = rest[Math.Min(2, rest.Length)..];
            return kind switch
            {
                (byte)'n' => '\n',
                (byte)'t' => '\t',
                (byte)'r' => '\r',
                (byte)'b' => '\b',
                (byte)'f' => '\f',
                (byte)'"' or (byte)'\\' or (byte)'/' => kind,
                _ => ReplacementCharacter
            };
        }

        var first = TakeCodeUnit(ref rest);
        if (!char.IsSurrogate((char)first))
        {
            return first;
        }

        if (!char.IsHighSurrogate((char)first) || !rest.StartsWith("\\u"u8))
        {
            return ReplacementCharacter;
        }

        var second = TakeCodeUnit(ref rest);
        return char.IsLowSurrogate((char)second) ? char.ConvertToUtf32((char)first, (char)second) : ReplacementCharacter;
    }

    private static int TakeCodeUnit(ref ReadOnlySpan<byte> rest)
    {
        rest = rest[2..];
        var codeUnit = 0;
        for (var i = 0; i < EscapedCodeUnitLength; i++)
        {
            if (rest.IsEmpty || !char.IsAsciiHexDigit((char)rest[0]))
            {
                return ReplacementCharacter;
            }

            var digit = rest[0];
            codeUnit = (codeUnit * 16) + (char.IsAsciiDigit((char)digit) ? digit - '0' : (digit | 0x20) - 'a' + 10);
            rest = rest[1..];
        }

        return codeUnit;
    }

    private static int WriteUtf8(int codePoint, Span<byte> destination)
    {
        if (codePoint < 0x80)
        {
            destination[0] = (byte)codePoint;
            return 1;
        }

        if (codePoint < 0x800)
        {
            destination[0] = (byte)(0xC0 | (codePoint >> 6));
            destination[1] = GetLaterByte(codePoint);
            return 2;
        }

        if (codePoint < 0x10000)
        {
            destination[0] = (byte)(0xE0 | (codePoint >> 12));
            destination[1] = GetLaterByte(codePoint >> 6);
            destination[2] = GetLaterByte(codePoint);
            return 3;
        }

        destination[0] = (byte)(0xF0 | (codePoint >> 18));
        destination[1] = GetLaterByte(codePoint >> 12);
        destination[2] = GetLaterByte(codePoint >> 6);
        destination[3] = GetLaterByte(codePoint);
        return 4;
    }

    private static byte GetLaterByte(int bits)
    {
        return (byte)(0x80 | (bits & 0x3F));
    }

    private static int FindTextEnd(ReadOnlySpan<byte> json, int start)
    {
        var i = start;
        while (i < json.Length && json[i] != '"')
        {
            i += json[i] == '\\' ? 2 : 1;
        }

        return Math.Min(i, json.Length);
    }

    private static int SkipColon(ReadOnlySpan<byte> json, int start)
    {
        var colon = SkipSpaces(json, start);
        return colon < json.Length && json[colon] == ':' ? SkipSpaces(json, colon + 1) : start;
    }

    private static int SkipSpaces(ReadOnlySpan<byte> json, int start)
    {
        var i = start;
        while (i < json.Length && json[i] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
        {
            i++;
        }

        return i;
    }

    private static bool IsEscaped(byte character)
    {
        return character is < (byte)' ' or (byte)'"' or (byte)'\\';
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
}
