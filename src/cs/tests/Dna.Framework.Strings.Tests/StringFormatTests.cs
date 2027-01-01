// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GC))]
[CollectionDefinition(nameof(GC), DisableParallelization = true)]
public sealed class StringFormatTests
{
    [Fact]
    public void WhenNumbersAreWritten_ThenTheyAreTheSameWithEveryCompiler()
    {
        var hash = 0xCBF29CE484222325;
        foreach (var format in StringFormatSamples.IntegerFormats)
        {
            foreach (var value in StringFormatSamples.Integers)
            {
                hash = AddToHash(hash, value, format);
                hash = AddToHash(hash, (int)value, format);
                hash = AddToHash(hash, (ulong)value, format);
            }
        }

        foreach (var format in StringFormatSamples.FixedFormats)
        {
            foreach (var value in StringFormatSamples.Doubles)
            {
                hash = AddToHash(hash, value, format);
                hash = AddToHash(hash, (float)value, format);
            }

            for (var i = 0; i < 1000; i++)
            {
                var value = StringFormatSamples.GetNumber(i);
                hash = AddToHash(hash, value, format);
                hash = AddToHash(hash, (float)value, format);
            }
        }

        Assert.Equal(17431328859487802170UL, hash);
    }

    [Fact]
    public void WhenIntegersOfAnySizeAreWritten_ThenEachIsInItsOwnSize()
    {
        Assert.Equal("FF", Utf8Strings.ToString((sbyte)-1, "X"u8));
        Assert.Equal("FFFF", Utf8Strings.ToString((short)-1, "X"u8));
        Assert.Equal("FFFFFFFF", Utf8Strings.ToString(-1, "X"u8));
        Assert.Equal("FFFFFFFFFFFFFFFF", Utf8Strings.ToString(-1L, "X"u8));
        Assert.Equal("200", Utf8Strings.ToString((byte)200));
        Assert.Equal("65535", Utf8Strings.ToString(ushort.MaxValue));
        Assert.Equal("4294967295", Utf8Strings.ToString(uint.MaxValue));
        Assert.Equal("18446744073709551615", Utf8Strings.ToString(ulong.MaxValue));
    }

    [Fact]
    public void WhenAHalfIsWritten_ThenItIsRoundedAwayFromZero()
    {
        Assert.Equal("0.13", Utf8Strings.ToString(0.125, "F2"u8));
        Assert.Equal("3", Utf8Strings.ToString(2.5, "F0"u8));
        Assert.Equal("-3", Utf8Strings.ToString(-2.5, "0"u8));
        Assert.Equal("2.68", Utf8Strings.ToString(2.675, "F2"u8));
        Assert.Equal("10.00", Utf8Strings.ToString(9.996, "F2"u8));
    }

    [Fact]
    public void WhenANumberIsRoundedToZero_ThenItHasNoMinus()
    {
        Assert.Equal("0.00", Utf8Strings.ToString(-0.001, "F2"u8));
        Assert.Equal("0", Utf8Strings.ToString(-0.0));
        Assert.Equal("0", Utf8Strings.ToString(-0.4f, "0"u8));
    }

    [Fact]
    public void GivenNoFormat_WhenNumbersAreWritten_ThenTheyHaveTheirPrecision()
    {
        foreach (var value in StringFormatSamples.Doubles)
        {
            Assert.Equal(value.ToString("G15", CultureInfo.InvariantCulture), Utf8Strings.ToString(value));
            var single = (float)value;
            Assert.Equal(single.ToString("G7", CultureInfo.InvariantCulture), Utf8Strings.ToString(single));
        }

        for (var i = 0; i < 10000; i++)
        {
            var value = StringFormatSamples.GetFraction(i) * Math.Pow(10, (i % 60) - 30);
            Assert.Equal(value.ToString("G15", CultureInfo.InvariantCulture), Utf8Strings.ToString(value));
        }
    }

    [Fact]
    public void GivenNaNOrInfinity_WhenItIsWritten_ThenItHasAName()
    {
        Assert.Equal("NaN", Utf8Strings.ToString(double.NaN));
        Assert.Equal("Infinity", Utf8Strings.ToString(double.PositiveInfinity));
        Assert.Equal("-Infinity", Utf8Strings.ToString(float.NegativeInfinity, "F2"u8));
    }

    [Fact]
    public void WhenTimesAreWritten_ThenTheyAreAsDotNetWritesThem()
    {
        var time = new DateTime(2026, 12, 5, 7, 4, 9, 87).AddTicks(6543);
        Assert.Equal("2026-12-05 07:04:09", Utf8Strings.ToString(new LocalTime(time.Ticks)));
        foreach (var format in new[] { "HH:mm:ss.fff", "yyyy-MM-dd", "yy/M/d h:m:s", "HH:mm:ss.fffffff", "dd.MM.yyyy HH:mm", "f ff ffff" })
        {
            Assert.Equal(time.ToString(format, CultureInfo.InvariantCulture), Utf8Strings.ToString(new LocalTime(time.Ticks), Encoding.ASCII.GetBytes(format)));
        }

        var afternoon = new LocalTime(2026, 1, 1, 15, 30, 0);
        Assert.Equal("03:30", Utf8Strings.ToString(afternoon, "hh:mm"u8));
    }

    [Fact]
    public void WhenDurationsAreWritten_ThenTheyAreAsDotNetWritesThem()
    {
        TimeSpan[] durations =
        [
            TimeSpan.Zero, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(1234.5), new TimeSpan(3, 4, 5, 6, 7),
            TimeSpan.FromTicks(-12345678), TimeSpan.MaxValue, TimeSpan.MinValue
        ];
        foreach (var duration in durations)
        {
            Assert.Equal(duration.ToString("c", CultureInfo.InvariantCulture), Utf8Strings.ToString(duration));
        }

        Assert.Equal("3.04:05:06.007", Utf8Strings.ToString(new TimeSpan(3, 4, 5, 6, 7), "d.hh:mm:ss.fff"u8));
    }

    [Fact]
    public void WhenBooleansCharactersAndTextAreWritten_ThenEachHasItsOwnText()
    {
        Assert.Equal("True", Utf8Strings.ToString(true));
        Assert.Equal("False", Utf8Strings.ToString(false));
        Assert.Equal("A", Utf8Strings.ToString('A'));
        Assert.Equal("é", Utf8Strings.ToString('é'));
        Assert.Equal("€", Utf8Strings.ToString('€'));
        Assert.Equal("�", Utf8Strings.ToString('\uD800'));
        Assert.Equal("Héllo", Utf8Strings.ToString("Héllo"u8));
        Assert.Equal(string.Empty, Utf8Strings.ToString(default));
    }

    [Fact]
    public void GivenAGamesOwnValue_WhenItIsWritten_ThenItFormatsItself()
    {
        Span<byte> text = stackalloc byte[64];
        var point = new FormattedPoint(3, -4);

        var length = Strings.Format(text, "at {0} and {1:00}"u8, 2, point, point, default, default, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal("at (3, -4) and (03, -04)", Encoding.UTF8.GetString(text[..length]));
    }

    [Fact]
    public void GivenTooLittleRoom_WhenAValueIsWritten_ThenItIsCut()
    {
        Span<byte> text = stackalloc byte[4];

        var length = StringFormatValue.FromInt32(123456).Write(text, default, out var isWhole);

        Assert.False(isWhole);
        Assert.Equal("1234", Encoding.UTF8.GetString(text[..length]));
    }

    [Fact]
    public void WhenATemplateIsWritten_ThenNoGarbageIsMade()
    {
        Span<byte> text = stackalloc byte[256];
        var time = new LocalTime(2026, 12, 5, 7, 4, 9);
        var point = new FormattedPoint(1, 2);
        _ = Strings.Format(text, "{0} {1:F2} {2:X8} {3:HH:mm:ss.fff} {4} {5}"u8, 6, 42, 3.25, 255u, time, TimeSpan.FromSeconds(90), point, out _);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var length = Strings.Format(text, "{0} {1:F2} {2:X8} {3:HH:mm:ss.fff} {4} {5}"u8, 6, 42, 3.25, 255u, time, TimeSpan.FromSeconds(90), point, out _);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal("42 3.25 000000FF 07:04:09.000 00:01:30 (1, 2)", Encoding.UTF8.GetString(text[..length]));
    }

    private static ulong AddToHash(
        ulong hash,
        in StringFormatValue value,
        string format)
    {
        var formatBytes = Encoding.ASCII.GetBytes(format);
        foreach (var character in Utf8Strings.ToString(value, formatBytes))
        {
            hash = (hash ^ character) * 0x100000001B3;
        }

        return hash * 0x100000001B3;
    }
}
