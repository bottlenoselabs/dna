// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
public sealed class StringFormatCheckTests : IDisposable
{
    public StringFormatCheckTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
    }

    [Theory]
    [InlineData("N2")]
    [InlineData("X")]
    [InlineData("F100")]
    [InlineData("0.0a")]
    public void ANumberFormatThatDnaDoesntKnowIsAProblem(string format)
    {
        var text = Utf8Strings.ToString(1.5, System.Text.Encoding.ASCII.GetBytes(format));

        Assert.Equal(string.Empty, text);
        Assert.Contains($"the format '{format}'", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void AFractionOfASecondWithMoreThanSevenDigitsIsAProblem()
    {
        var text = Utf8Strings.ToString(DateTime.UnixEpoch, "ffffffff"u8);

        Assert.Equal(string.Empty, text);
        Assert.Contains("the format 'ffffffff'", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void APlaceholderWithoutAValueIsAProblem()
    {
        Span<byte> text = stackalloc byte[64];

        var length = StringUtf8.Format(text, "{0} and {1}"u8, 1, 7, default, default, default, out _);

        Assert.Equal("7 and ", System.Text.Encoding.UTF8.GetString(text[..length]));
        Assert.Contains("'{1}', but it was given 1 values", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }
}
