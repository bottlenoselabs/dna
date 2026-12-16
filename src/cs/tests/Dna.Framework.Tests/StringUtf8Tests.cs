// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StringUtf8Tests
{
    private static readonly string[] Texts =
    [
        "", "Hello", "Héllo", "€100", "日本語", "🙂 and 🚀", "a\u0000b", "\uD800", "\uDC00", "x\uD800y", "\uDC00\uD800", "🙂\uD83D",
        "߿ࠀ￿", "\U0010FFFF"
    ];

    private static readonly byte[][] InvalidUtf8 =
    [
        [0x80], [0xC0, 0x80], [0xC1, 0xBF], [0xC2], [0xE0, 0x80, 0x80], [0xE0, 0xA0], [0xED, 0xA0, 0x80], [0xEF, 0xBF],
        [0xF0, 0x80, 0x80, 0x80], [0xF0, 0x90, 0x80], [0xF4, 0x90, 0x80, 0x80], [0xF5, 0x80], [0xFF, 0x41], [0x41, 0xE2, 0x82, 0x41]
    ];

    [Fact]
    public void TextIsWrittenAsUtf8AsDotNetWritesIt()
    {
        foreach (var text in Texts)
        {
            var bytes = new byte[64];

            var length = StringUtf8.Write(text.AsSpan(), bytes, out var isWhole);

            Assert.True(isWhole);
            Assert.Equal(Encoding.UTF8.GetBytes(text), bytes[..length]);
        }
    }

    [Fact]
    public void Utf8IsReadAsDotNetReadsIt()
    {
        foreach (var text in Texts)
        {
            AssertReadAsDotNet(Encoding.UTF8.GetBytes(text));
        }

        foreach (var utf8 in InvalidUtf8)
        {
            AssertReadAsDotNet(utf8);
        }

        var bits = 1UL;
        for (var i = 0; i < 2000; i++)
        {
            var utf8 = new byte[(i % 12) + 1];
            for (var j = 0; j < utf8.Length; j++)
            {
                bits ^= bits << 13;
                bits ^= bits >> 7;
                bits ^= bits << 17;
                utf8[j] = (byte)bits;
            }

            AssertReadAsDotNet(utf8);
        }
    }

    [Fact]
    public void WhatDoesntFitIsLeftOutWhole()
    {
        Span<byte> bytes = stackalloc byte[5];
        Span<char> chars = stackalloc char[3];

        var byteLength = StringUtf8.Write("ab🙂".AsSpan(), bytes, out var isWholeBytes);
        var charLength = StringUtf8.Write("ab🙂"u8, chars, out var isWholeChars);

        Assert.False(isWholeBytes);
        Assert.Equal(2, byteLength);
        Assert.False(isWholeChars);
        Assert.Equal(2, charLength);
    }

    private static void AssertReadAsDotNet(byte[] utf8)
    {
        var chars = new char[64];

        var length = StringUtf8.Write(utf8, chars, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(Encoding.UTF8.GetString(utf8), new string(chars, 0, length));
    }
}
