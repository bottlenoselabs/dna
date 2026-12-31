// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class Utf8Tests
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

    [Theory]
    [InlineData(0x41)]
    [InlineData(0xE9)]
    [InlineData(0x20AC)]
    [InlineData(0x1F642)]
    public void WhenACharacterIsWritten_ThenItIsAsDotNetEncodesIt(int character)
    {
        var expected = Encoding.UTF8.GetBytes(char.ConvertFromUtf32(character));
        var destination = new byte[4];

        var length = Utf8.Write(character, destination, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, destination[..length]);
    }

    [Theory]
    [InlineData(0x41)]
    [InlineData(0xE9)]
    [InlineData(0x20AC)]
    [InlineData(0x1F642)]
    public void GivenTooLittleRoom_WhenACharacterIsWritten_ThenNothingIsWritten(int character)
    {
        var expected = Encoding.UTF8.GetBytes(char.ConvertFromUtf32(character));

        var shortLength = Utf8.Write(character, new byte[expected.Length - 1], out var isShortWhole);

        Assert.False(isShortWhole);
        Assert.Equal(0, shortLength);
    }

    [Theory]
    [InlineData("", 0, 0)]
    [InlineData("-", 0, 0)]
    [InlineData("abc", 0, 0)]
    [InlineData("42", 42, 2)]
    [InlineData("-42", -42, 3)]
    [InlineData("+42", 42, 3)]
    [InlineData("007 kB", 7, 3)]
    [InlineData("9223372036854775807", long.MaxValue, 19)]
    [InlineData("9223372036854775808", 0, 0)]
    [InlineData("-9223372036854775808", long.MinValue, 20)]
    [InlineData("-9223372036854775809", 0, 0)]
    public void WhenTextIsReadAsALong_ThenItGivesTheValueAndLengthOfItsNumber(
        string text,
        long expected,
        int expectedLength)
    {
        var length = Utf8.ReadInteger(Encoding.UTF8.GetBytes(text), out long actual);

        Assert.Equal(expectedLength, length);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("2147483647", int.MaxValue, 10)]
    [InlineData("2147483648", 0, 0)]
    [InlineData("-2147483648", int.MinValue, 11)]
    [InlineData("-2147483649", 0, 0)]
    public void WhenTextIsReadAsAnInt_ThenANumberThatDoesNotFitIsNotRead(
        string text,
        int expected,
        int expectedLength)
    {
        var length = Utf8.ReadInteger(Encoding.UTF8.GetBytes(text), out int actual);

        Assert.Equal(expectedLength, length);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void WhenTextIsWrittenAsUtf8_ThenItIsAsDotNetWritesIt()
    {
        foreach (var text in Texts)
        {
            var bytes = new byte[64];

            var length = Utf8.Write(text.AsSpan(), bytes, out var isWhole);

            Assert.True(isWhole);
            Assert.Equal(Encoding.UTF8.GetBytes(text), bytes[..length]);
        }
    }

    [Fact]
    public void WhenUtf8IsRead_ThenItIsAsDotNetReadsIt()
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
    public void GivenTooLittleRoom_WhenTextIsWrittenAsUtf8_ThenWhatDoesNotFitIsLeftOutWhole()
    {
        Span<byte> bytes = stackalloc byte[5];

        var byteLength = Utf8.Write("ab🙂".AsSpan(), bytes, out var isWholeBytes);

        Assert.False(isWholeBytes);
        Assert.Equal(2, byteLength);
    }

    [Fact]
    public void GivenTooLittleRoom_WhenUtf8IsRead_ThenWhatDoesNotFitIsLeftOutWhole()
    {
        Span<char> chars = stackalloc char[3];

        var charLength = Utf16.Write("ab🙂"u8, chars, out var isWholeChars);

        Assert.False(isWholeChars);
        Assert.Equal(2, charLength);
    }

    private static void AssertReadAsDotNet(byte[] utf8)
    {
        var chars = new char[64];

        var length = Utf16.Write(utf8, chars, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(Encoding.UTF8.GetString(utf8), new string(chars, 0, length));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(9, 4)]
    [InlineData(-1, 0)]
    public void WhenTheStartOfACharacterIsFound_ThenItIsItsFirstByte(int index, int start)
    {
        Assert.Equal(start, Utf8.FindCharacterStart("aéb"u8, index));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 3)]
    [InlineData(3, 4)]
    [InlineData(4, 4)]
    public void WhenTheNextCharacterIsFound_ThenItIsAfterAllOfItsBytes(int index, int next)
    {
        Assert.Equal(next, Utf8.FindNextCharacter("aéb"u8, index));
    }

    [Theory]
    [InlineData('a', 'A')]
    [InlineData('A', 'A')]
    [InlineData('1', '1')]
    [InlineData('é', 'É')]
    [InlineData('ÿ', 'Ÿ')]
    [InlineData('ß', 'ß')]
    [InlineData('ž', 'Ž')]
    [InlineData('я', 'Я')]
    [InlineData('ё', 'Ё')]
    [InlineData('語', '語')]
    [InlineData(0x1F642, 0x1F642)]
    [InlineData(0xD800, 0xD800)]
    [InlineData(-1, -1)]
    public void WhenACharacterIsMadeUppercase_ThenOnlyALowercaseLetterChanges(int character, int uppercase)
    {
        Assert.Equal(uppercase, Utf8.ToUpper(character));
    }

    [Theory]
    [InlineData((byte)'A', (byte)'a')]
    [InlineData((byte)'Z', (byte)'z')]
    [InlineData((byte)'a', (byte)'a')]
    [InlineData((byte)'@', (byte)'@')]
    [InlineData((byte)'[', (byte)'[')]
    [InlineData((byte)0xC9, (byte)0xC9)]
    public void WhenAByteIsMadeLowercase_ThenOnlyAnAsciiLetterChanges(byte value, byte lowercase)
    {
        Assert.Equal(lowercase, Utf8.ToLowerAscii(value));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("0123456789", true)]
    [InlineData("12a", false)]
    [InlineData("-1", false)]
    [InlineData("1/", false)]
    [InlineData("1:", false)]
    public void WhenTextIsCheckedForDigits_ThenEachByteHasToBeOne(string text, bool isDigits)
    {
        Assert.Equal(isDigits, Utf8.IsDigits(Encoding.UTF8.GetBytes(text)));
    }
}
