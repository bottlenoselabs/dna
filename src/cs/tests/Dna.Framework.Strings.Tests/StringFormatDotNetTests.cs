// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StringFormatDotNetTests
{
    [Fact]
    public void WhenIntegersAreWritten_ThenTheyAreAsDotNetWritesThem()
    {
        foreach (var format in StringFormatSamples.IntegerFormats)
        {
            var utf8Format = Encoding.ASCII.GetBytes(format);
            foreach (var value in StringFormatSamples.Integers)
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
    public void WhenFixedNumbersAreWritten_ThenTheyAreAsDotNetWritesThem()
    {
        foreach (var format in StringFormatSamples.FixedFormats)
        {
            var utf8Format = Encoding.ASCII.GetBytes(format);
            foreach (var value in StringFormatSamples.Doubles)
            {
                Assert.Equal(FormatWithDotNet(value, format), Utf8Strings.ToString(value, utf8Format));
                var single = (float)value;
                Assert.Equal(FormatWithDotNet(single, format), Utf8Strings.ToString(single, utf8Format));
            }
        }
    }

    [Fact]
    public void WhenRandomFixedNumbersAreWritten_ThenTheyAreAsDotNetWritesThem()
    {
        for (var i = 0; i < 10000; i++)
        {
            var value = Math.Round(StringFormatSamples.GetNumber(i), i % 6);
            Assert.Equal(FormatWithDotNet(value, "F2"), Utf8Strings.ToString(value, "F2"u8));
            Assert.Equal(FormatWithDotNet(value, "0.0"), Utf8Strings.ToString(value, "0.0"u8));
            Assert.Equal(FormatWithDotNet((float)value, "F3"), Utf8Strings.ToString((float)value, "F3"u8));
        }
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
}
