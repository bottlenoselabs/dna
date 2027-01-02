// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class ClaudeMessage
{
    private const int MaximumEscapedBytes = 6;
    private const int BytesPerGroup = 3;
    private const int DigitsPerGroup = 4;
    private const int GroupsPerPart = 256;

    private static ReadOnlySpan<byte> Start => "{\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":["u8;

    private static ReadOnlySpan<byte> PictureStart => "{\"type\":\"image\",\"source\":{\"type\":\"base64\",\"media_type\":\"image/png\",\"data\":\""u8;

    private static ReadOnlySpan<byte> PictureEnd => "\"}},"u8;

    private static ReadOnlySpan<byte> TextStart => "{\"type\":\"text\",\"text\":\""u8;

    private static ReadOnlySpan<byte> End => "\"}]}}\n"u8;

    private static ReadOnlySpan<byte> Digits => "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"u8;

    public static StringBounded Create(StringSpan text, ReadOnlySpan<byte> png)
    {
        var pictureBytes = png.IsEmpty ? 0 : PictureStart.Length + GetBase64Length(png.Length) + PictureEnd.Length;
        var textBytes = TextStart.Length + (text.Length * MaximumEscapedBytes);
        var message = StringBounded.Create(Memory.Allocator, Start.Length + pictureBytes + textBytes + End.Length);
        _ = message.Append(Start);
        if (!png.IsEmpty)
        {
            _ = message.Append(PictureStart);
            AppendBase64(message, png);
            _ = message.Append(PictureEnd);
        }

        _ = message.Append(TextStart);
        JsonFunctions.AppendEscaped(message, text);
        _ = message.Append(End);
        return message;
    }

    private static int GetBase64Length(int length)
    {
        return (length + BytesPerGroup - 1) / BytesPerGroup * DigitsPerGroup;
    }

    private static void AppendBase64(StringBounded message, ReadOnlySpan<byte> bytes)
    {
        Span<byte> part = stackalloc byte[GroupsPerPart * DigitsPerGroup];
        var rest = bytes;
        while (!rest.IsEmpty)
        {
            var length = 0;
            while (!rest.IsEmpty && length < part.Length)
            {
                var group = rest[..Math.Min(BytesPerGroup, rest.Length)];
                WriteGroup(group, part.Slice(length, DigitsPerGroup));
                rest = rest[group.Length..];
                length += DigitsPerGroup;
            }

            _ = message.Append(part[..length]);
        }
    }

    private static void WriteGroup(ReadOnlySpan<byte> group, Span<byte> digits)
    {
        var second = group.Length > 1 ? group[1] : 0;
        var third = group.Length > 2 ? group[2] : 0;
        digits[0] = Digits[group[0] >> 2];
        digits[1] = Digits[((group[0] & 0b11) << 4) | (second >> 4)];
        digits[2] = group.Length > 1 ? Digits[((second & 0b1111) << 2) | (third >> 6)] : (byte)'=';
        digits[3] = group.Length > 2 ? Digits[third & 0b111111] : (byte)'=';
    }
}
