// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Buffers.Text;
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

    private static readonly string[] Integers =
    [
        "", "0", "7", "42", "-42", "+42", "-", "+", "--1", "007", "12abc", "abc", " 1", "1 ", "4-7", "3,5", "16384 kB",
        "2147483647", "2147483648", "-2147483648", "-2147483649", "9223372036854775807", "9223372036854775808",
        "-9223372036854775808", "-9223372036854775809", "99999999999999999999", "0x10", "1.5"
    ];

    [Theory]
    [InlineData(0x41)]
    [InlineData(0xE9)]
    [InlineData(0x20AC)]
    [InlineData(0x1F642)]
    public void ACharacterIsWrittenAsDotNetEncodesIt(int character)
    {
        var expected = Encoding.UTF8.GetBytes(char.ConvertFromUtf32(character));
        var destination = new byte[4];

        var length = StringUtf8.Write(character, destination, out var isWhole);
        var shortLength = StringUtf8.Write(character, new byte[expected.Length - 1], out var isShortWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, destination[..length]);
        Assert.False(isShortWhole);
        Assert.Equal(0, shortLength);
    }

    [Fact]
    public void WholeNumbersAreReadAsDotNetReadsThem()
    {
        foreach (var text in Integers)
        {
            var utf8 = Encoding.UTF8.GetBytes(text);
            var isLong = Utf8Parser.TryParse(utf8, out long expectedLong, out var expectedLongLength);
            var isInt = Utf8Parser.TryParse(utf8, out int expectedInt, out var expectedIntLength);

            var longLength = StringUtf8.ReadInteger(utf8, out long actualLong);
            var intLength = StringUtf8.ReadInteger(utf8, out int actualInt);

            Assert.Equal(isLong ? expectedLongLength : 0, longLength);
            Assert.Equal(isLong ? expectedLong : 0, actualLong);
            Assert.Equal(isInt ? expectedIntLength : 0, intLength);
            Assert.Equal(isInt ? expectedInt : 0, actualInt);
        }
    }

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

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "0.0000001")]
    [InlineData(166667, "0.0166667")]
    [InlineData(10000000, "1")]
    [InlineData(25000000, "2.5")]
    [InlineData(-25000000, "-2.5")]
    [InlineData(123456789012345, "12345678.9012345")]
    public void SecondsAreWrittenExactly(long ticks, string expected)
    {
        var text = new byte[32];

        var length = StringUtf8.WriteSeconds(TimeSpan.FromTicks(ticks), text, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(text, 0, length));
        if (ticks >= 0)
        {
            Assert.True(StringUtf8.ReadSeconds(text.AsSpan(0, length), out var read));
            Assert.Equal(ticks, read.Ticks);
        }
    }

    [Theory]
    [InlineData(0f, "0")]
    [InlineData(1f, "1")]
    [InlineData(-1f, "-1")]
    [InlineData(0.1f, "0.1")]
    [InlineData(120.5f, "120.5")]
    [InlineData(412.34766f, "412.34766")]
    [InlineData(16777216f, "16777216")]
    [InlineData(1e-7f, "1E-07")]
    public void AFloatIsWrittenShortAndReadBackTheSame(float value, string expected)
    {
        var text = new byte[64];

        var length = StringUtf8.WriteFloat(value, text, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(text, 0, length));
        Assert.True(StringUtf8.ReadFloat(text.AsSpan(0, length), out var read));
        Assert.Equal(value, read);
    }

    [Fact]
    public void EveryKindOfFloatIsReadBackTheSame()
    {
        var text = new byte[64];
        float[] edges = [float.Epsilon, -float.Epsilon, float.MaxValue, float.MinValue, 1.17549435E-38f, 3.4e38f, 1e-45f, 0.3f, 1f / 3];
        var values = edges.Concat(Enumerable.Range(0, 20000).Select(static i => BitConverter.UInt32BitsToSingle((uint)i * 214757u)))
            .Where(float.IsFinite);

        foreach (var value in values)
        {
            var length = StringUtf8.WriteFloat(value, text, out _);

            Assert.True(StringUtf8.ReadFloat(text.AsSpan(0, length), out var read), Encoding.UTF8.GetString(text, 0, length));
            Assert.Equal(BitConverter.SingleToInt32Bits(value), BitConverter.SingleToInt32Bits(read));
        }
    }

    [Theory]
    [InlineData("12", 12f)]
    [InlineData("+1.5", 1.5f)]
    [InlineData(".5", 0.5f)]
    [InlineData("5.", 5f)]
    [InlineData("2.5e3", 2500f)]
    [InlineData("1E+02", 100f)]
    [InlineData("0.000000000000000000000000000000000000000000001", 1e-45f)]
    [InlineData("123456789012345678901234567890", 1.2345679e29f)]
    public void AFloatIsReadFromDecimalText(string text, float expected)
    {
        Assert.True(StringUtf8.ReadFloat(Encoding.UTF8.GetBytes(text), out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData(".")]
    [InlineData("1e")]
    [InlineData("e5")]
    [InlineData("1.2.3")]
    [InlineData("1 ")]
    [InlineData("1e999")]
    [InlineData("1e39")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void TextThatIsntAFloatIsntRead(string text)
    {
        Assert.False(StringUtf8.ReadFloat(Encoding.UTF8.GetBytes(text), out _));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(9, 4)]
    [InlineData(-1, 0)]
    public void ACharacterStartsAtItsFirstByte(int index, int start)
    {
        Assert.Equal(start, StringUtf8.FindCharacterStart("aéb"u8, index));
    }
}
