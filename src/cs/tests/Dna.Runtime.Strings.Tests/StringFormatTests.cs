// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Runtime.Tests;

[Collection(nameof(GC))]
[CollectionDefinition(nameof(GC), DisableParallelization = true)]
public sealed class StringFormatTests
{
    private static readonly string[] IntegerFormats = ["", "D", "D5", "d3", "X", "X2", "X8", "x", "x4", "0", "00", "0000", "F0", "F2", "0.00", "0.##"];

    private static readonly string[] FixedFormats = ["F", "F0", "F1", "F2", "F3", "F6", "0", "0.0", "0.00", "0.000", "00", "000.0", "0.##", "0.0#", "#.##"];

    private static readonly long[] Integers = [0, 1, 7, 9, 10, 42, 99, 100, 255, 1000, 65535, 123456789, int.MaxValue, long.MaxValue, -1, -9, -42, -1000, int.MinValue, long.MinValue];

    private static readonly double[] Doubles =
    [
        0, 1, 0.5, 1.5, 2.5, 0.125, 0.375, 1.005, 9.996, 99.95, 123.456, 0.001, 0.0005, 1e-7, 3.14159265358979, 1e10, 12345678.9,
        987654321.123, 1e15, -1, -0.75, -2.5, -123.456, -99.95, 0.1, 0.2, 0.3, 0.7, 1.0 / 3, 2.0 / 3, 100.0 / 7, 6.02214076e23
    ];

    [Fact]
    public void IntegersAreWrittenAsDotNetWritesThem()
    {
        foreach (var format in IntegerFormats)
        {
            var utf8Format = Encoding.ASCII.GetBytes(format);
            foreach (var value in Integers)
            {
                Assert.Equal(value.ToString(format, CultureInfo.InvariantCulture), Utf8Strings.ToString(value, utf8Format));
                if (value is >= int.MinValue and <= int.MaxValue)
                {
                    var small = (int)value;
                    Assert.Equal(small.ToString(format, CultureInfo.InvariantCulture), Utf8Strings.ToString(small, utf8Format));
                }

                if (value >= 0)
                {
                    var unsigned = (ulong)value;
                    Assert.Equal(unsigned.ToString(format, CultureInfo.InvariantCulture), Utf8Strings.ToString(unsigned, utf8Format));
                }
            }
        }
    }

    [Fact]
    public void SmallIntegersAreWrittenInTheirOwnSize()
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
    public void FixedNumbersAreWrittenAsDotNetWritesThem()
    {
        foreach (var format in FixedFormats)
        {
            var utf8Format = Encoding.ASCII.GetBytes(format);
            foreach (var value in Doubles)
            {
                Assert.Equal(FormatWithDotNet(value, format), Utf8Strings.ToString(value, utf8Format));
                var single = (float)value;
                Assert.Equal(FormatWithDotNet(single, format), Utf8Strings.ToString(single, utf8Format));
            }
        }
    }

    [Fact]
    public void RandomFixedNumbersAreWrittenAsDotNetWritesThem()
    {
        for (var i = 0; i < 10000; i++)
        {
            var value = Math.Round(GetSample(i) * Math.Pow(10, (i % 15) - 3), i % 6);
            Assert.Equal(FormatWithDotNet(value, "F2"), Utf8Strings.ToString(value, "F2"u8));
            Assert.Equal(FormatWithDotNet(value, "0.0"), Utf8Strings.ToString(value, "0.0"u8));
            Assert.Equal(FormatWithDotNet((float)value, "F3"), Utf8Strings.ToString((float)value, "F3"u8));
        }
    }

    [Fact]
    public void AHalfIsRoundedAwayFromZero()
    {
        Assert.Equal("0.13", Utf8Strings.ToString(0.125, "F2"u8));
        Assert.Equal("3", Utf8Strings.ToString(2.5, "F0"u8));
        Assert.Equal("-3", Utf8Strings.ToString(-2.5, "0"u8));
        Assert.Equal("2.68", Utf8Strings.ToString(2.675, "F2"u8));
        Assert.Equal("10.00", Utf8Strings.ToString(9.996, "F2"u8));
    }

    [Fact]
    public void ANumberRoundedToZeroHasNoMinus()
    {
        Assert.Equal("0.00", Utf8Strings.ToString(-0.001, "F2"u8));
        Assert.Equal("0", Utf8Strings.ToString(-0.0));
        Assert.Equal("0", Utf8Strings.ToString(-0.4f, "0"u8));
    }

    [Fact]
    public void NumbersWithoutAFormatHaveTheirPrecision()
    {
        foreach (var value in Doubles)
        {
            Assert.Equal(value.ToString("G15", CultureInfo.InvariantCulture), Utf8Strings.ToString(value));
            var single = (float)value;
            Assert.Equal(single.ToString("G7", CultureInfo.InvariantCulture), Utf8Strings.ToString(single));
        }

        for (var i = 0; i < 10000; i++)
        {
            var value = GetSample(i) * Math.Pow(10, (i % 60) - 30);
            Assert.Equal(value.ToString("G15", CultureInfo.InvariantCulture), Utf8Strings.ToString(value));
        }
    }

    [Fact]
    public void NumbersThatArentNumbersHaveNames()
    {
        Assert.Equal("NaN", Utf8Strings.ToString(double.NaN));
        Assert.Equal("Infinity", Utf8Strings.ToString(double.PositiveInfinity));
        Assert.Equal("-Infinity", Utf8Strings.ToString(float.NegativeInfinity, "F2"u8));
    }

    [Fact]
    public void TimesAreWrittenAsDotNetWritesThem()
    {
        var time = new DateTime(2026, 12, 5, 7, 4, 9, 87).AddTicks(6543);
        Assert.Equal("2026-12-05 07:04:09", Utf8Strings.ToString(time));
        foreach (var format in new[] { "HH:mm:ss.fff", "yyyy-MM-dd", "yy/M/d h:m:s", "HH:mm:ss.fffffff", "dd.MM.yyyy HH:mm", "f ff ffff" })
        {
            Assert.Equal(time.ToString(format, CultureInfo.InvariantCulture), Utf8Strings.ToString(time, Encoding.ASCII.GetBytes(format)));
        }

        var afternoon = new DateTime(2026, 1, 1, 15, 30, 0);
        Assert.Equal("03:30", Utf8Strings.ToString(afternoon, "hh:mm"u8));
    }

    [Fact]
    public void DurationsAreWrittenAsDotNetWritesThem()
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
    public void OtherValuesAreWritten()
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
    public void AGamesOwnValueFormatsItself()
    {
        Span<byte> text = stackalloc byte[64];
        var point = new FormattedPoint(3, -4);

        var length = Strings.Format(text, "at {0} and {1:00}"u8, 2, point, point, default, default, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal("at (3, -4) and (03, -04)", Encoding.UTF8.GetString(text[..length]));
    }

    [Fact]
    public void AValueThatDoesntFitIsCut()
    {
        Span<byte> text = stackalloc byte[4];

        var length = StringFormatValue.FromInt32(123456).Write(text, default, out var isWhole);

        Assert.False(isWhole);
        Assert.Equal("1234", Encoding.UTF8.GetString(text[..length]));
    }

    [Fact]
    public void FormattingMakesNoGarbage()
    {
        Span<byte> text = stackalloc byte[256];
        var time = new DateTime(2026, 12, 5, 7, 4, 9);
        var point = new FormattedPoint(1, 2);
        _ = Strings.Format(text, "{0} {1:F2} {2:X8} {3:HH:mm:ss.fff} {4} {5}"u8, 6, 42, 3.25, 255u, time, TimeSpan.FromSeconds(90), point, out _);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var length = Strings.Format(text, "{0} {1:F2} {2:X8} {3:HH:mm:ss.fff} {4} {5}"u8, 6, 42, 3.25, 255u, time, TimeSpan.FromSeconds(90), point, out _);

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal("42 3.25 000000FF 07:04:09.000 00:01:30 (1, 2)", Encoding.UTF8.GetString(text[..length]));
    }

    private static string FormatWithDotNet(double value, string format)
    {
        return WithoutNegativeZero(value.ToString(ToCustomFormat(format), CultureInfo.InvariantCulture));
    }

    private static string FormatWithDotNet(float value, string format)
    {
        return WithoutNegativeZero(value.ToString(ToCustomFormat(format), CultureInfo.InvariantCulture));
    }

    private static string ToCustomFormat(string format)
    {
        if (format.Length == 0 || format[0] != 'F')
        {
            return format;
        }

        var decimals = format.Length == 1 ? 2 : int.Parse(format.AsSpan(1), CultureInfo.InvariantCulture);
        return decimals == 0 ? "0" : "0." + new string('0', decimals);
    }

    private static string WithoutNegativeZero(string text)
    {
        return text.StartsWith('-', StringComparison.Ordinal) && !text.AsSpan().ContainsAnyExceptInRange('-', '0') ? text[1..] : text;
    }

    private static double GetSample(int index)
    {
        var bits = (ulong)(index + 1) * 0x9E3779B97F4A7C15;
        bits ^= bits >> 31;
        bits *= 0xBF58476D1CE4E5B9;
        bits ^= bits >> 29;
        return ((double)(bits >> 11) / (1UL << 53)) - 0.5;
    }
}
