// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public static class Utf8
{
    public const int ReplacementCodePoint = 0xFFFD;
    public const int FirstSupplementaryCodePoint = 0x10000;

    private const int MaximumBytesPerCodePoint = 4;

    public static int Write(
        ReadOnlySpan<byte> utf8,
        Span<byte> destination,
        out bool isWhole)
    {
        var length = Math.Min(utf8.Length, destination.Length);
        while (length > 0 && length < utf8.Length && IsContinuationByte(utf8[length]))
        {
            length--;
        }

        utf8[..length].CopyTo(destination);
        isWhole = length == utf8.Length;
        return length;
    }

    public static int Write(
        int character,
        Span<byte> destination,
        out bool isWhole)
    {
        Span<byte> bytes = stackalloc byte[MaximumBytesPerCodePoint];
        var count = WriteCodePoint(character, bytes);
        isWhole = count <= destination.Length;
        if (!isWhole)
        {
            return 0;
        }

        bytes[..count].CopyTo(destination);
        return count;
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
            var code = Utf16.ReadCodePoint(text[index..], out var consumed);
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
        char character,
        Span<byte> destination,
        out bool isWhole)
    {
        return Write(new ReadOnlySpan<char>(in character), destination, out isWhole);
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

    public static bool ContainsIgnoringCase(ReadOnlySpan<byte> utf8, ReadOnlySpan<byte> part)
    {
        for (var start = 0; start + part.Length <= utf8.Length; start++)
        {
            var isMatch = true;
            for (var i = 0; i < part.Length && isMatch; i++)
            {
                isMatch = ToLowerAscii(utf8[start + i]) == ToLowerAscii(part[i]);
            }

            if (isMatch)
            {
                return true;
            }
        }

        return false;
    }

    public static byte ToLowerAscii(byte value)
    {
        return value is >= (byte)'A' and <= (byte)'Z' ? (byte)(value + ('a' - 'A')) : value;
    }

    public static int ToUpper(int codePoint)
    {
        return Rune.IsValid(codePoint) ? Rune.ToUpperInvariant(new Rune(codePoint)).Value : codePoint;
    }

    public static bool IsDigits(ReadOnlySpan<byte> utf8)
    {
        foreach (var character in utf8)
        {
            if ((uint)(character - '0') > 9)
            {
                return false;
            }
        }

        return true;
    }

    public static int FindCharacterStart(ReadOnlySpan<byte> utf8, int index)
    {
        var start = Math.Clamp(index, 0, utf8.Length);
        while (start > 0 && start < utf8.Length && IsContinuationByte(utf8[start]))
        {
            start--;
        }

        return start;
    }

    public static int FindNextCharacter(ReadOnlySpan<byte> utf8, int index)
    {
        var next = index + 1;
        while (next < utf8.Length && IsContinuationByte(utf8[next]))
        {
            next++;
        }

        return Math.Min(next, utf8.Length);
    }

    public static int ReadCodePoint(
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

    private static bool IsContinuationByte(byte value)
    {
        return (value & 0xC0) == 0x80;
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
