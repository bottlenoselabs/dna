// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StringsNumbersTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "0.0000001")]
    [InlineData(166667, "0.0166667")]
    [InlineData(10000000, "1")]
    [InlineData(25000000, "2.5")]
    [InlineData(-25000000, "-2.5")]
    [InlineData(123456789012345, "12345678.9012345")]
    public void WhenSecondsAreWritten_ThenTheyAreExact(long ticks, string expected)
    {
        var text = new byte[32];

        var length = Strings.WriteSeconds(TimeSpan.FromTicks(ticks), text, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(text, 0, length));
        if (ticks >= 0)
        {
            Assert.True(Strings.ReadSeconds(text.AsSpan(0, length), out var read));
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
    public void WhenAFloatIsWritten_ThenItIsShortAndReadBackTheSame(float value, string expected)
    {
        var text = new byte[64];

        var length = Strings.WriteFloat(value, text, out var isWhole);

        Assert.True(isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(text, 0, length));
        Assert.True(Strings.ReadFloat(text.AsSpan(0, length), out var read));
        Assert.Equal(value, read);
    }

    [Fact]
    public void WhenAnyKindOfFloatIsWritten_ThenItIsReadBackTheSame()
    {
        float[] edges = [float.Epsilon, -float.Epsilon, float.MaxValue, float.MinValue, 1.17549435E-38f, 3.4e38f, 1e-45f, 0.3f, 1f / 3];
        foreach (var edge in edges)
        {
            CheckIsReadBackTheSame(edge);
        }

        for (var i = 0U; i < 20000; i++)
        {
            var value = BitConverter.UInt32BitsToSingle(i * 214757U);
            if (float.IsFinite(value))
            {
                CheckIsReadBackTheSame(value);
            }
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
    public void WhenDecimalTextIsRead_ThenItGivesItsFloat(string text, float expected)
    {
        Assert.True(Strings.ReadFloat(Encoding.UTF8.GetBytes(text), out var value));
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
    public void GivenTextThatIsNotAFloat_WhenItIsRead_ThenItGivesNoFloat(string text)
    {
        Assert.False(Strings.ReadFloat(Encoding.UTF8.GetBytes(text), out _));
    }

    private static void CheckIsReadBackTheSame(float value)
    {
        var text = new byte[64];

        var length = Strings.WriteFloat(value, text, out _);

        Assert.True(Strings.ReadFloat(text.AsSpan(0, length), out var read), Encoding.UTF8.GetString(text, 0, length));
        Assert.Equal(BitConverter.SingleToInt32Bits(value), BitConverter.SingleToInt32Bits(read));
    }
}
