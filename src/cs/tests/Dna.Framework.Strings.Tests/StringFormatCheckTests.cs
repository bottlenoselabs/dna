// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Checks))]
[CollectionDefinition(nameof(Checks), DisableParallelization = true)]
public sealed class StringFormatCheckTests : IDisposable
{
    public StringFormatCheckTests()
    {
        FailedChecks.Capture();
    }

    public void Dispose()
    {
        FailedChecks.Release();
    }

    [Theory]
    [InlineData("N2")]
    [InlineData("X")]
    [InlineData("F100")]
    [InlineData("0.0a")]
    public void GivenANumberFormatThatDnaDoesNotKnow_WhenANumberIsWritten_ThenACheckFails(string format)
    {
        var text = Utf8Strings.ToString(1.5, System.Text.Encoding.ASCII.GetBytes(format));

        Assert.Equal(string.Empty, text);
        Assert.Contains($"the format '{format}'", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAFractionOfASecondWithMoreThanSevenDigits_WhenATimeIsWritten_ThenACheckFails()
    {
        var text = Utf8Strings.ToString(default(LocalTime), "ffffffff"u8);

        Assert.Equal(string.Empty, text);
        Assert.Contains("the format 'ffffffff'", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPlaceholderWithoutAValue_WhenATemplateIsWritten_ThenACheckFails()
    {
        Span<byte> text = stackalloc byte[64];

        var length = Strings.Format(text, "{0} and {1}"u8, 1, 7, default, default, default, out _);

        Assert.Equal("7 and ", System.Text.Encoding.UTF8.GetString(text[..length]));
        Assert.Contains("'{1}', but it was given 1 values", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPlaceholderWithoutAValue_WhenATemplateIsAppended_ThenACheckFails()
    {
        var text = default(StringInline);

        _ = text.AppendFormat("{0} and {1}"u8, 7);

        Assert.Equal("7 and ", Utf8Strings.ToString(text));
        Assert.Contains("it was given 1 values", Assert.Single(FailedChecks.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void WhenAnInlineStringBecomesTooLong_ThenACheckFailsAndSaysWhich()
    {
        var text = default(StringInline);

        _ = text.Append(System.Text.Encoding.ASCII.GetBytes(new string('n', 1000)));

        var message = Assert.Single(FailedChecks.Messages);
        Assert.Contains($"at most {StringInline.MaximumLength} bytes", message, StringComparison.Ordinal);
        Assert.Contains($"after '{new string('n', StringInline.MaximumLength)}', is left out", message, StringComparison.Ordinal);
    }

    [Fact]
    public void WhenACheckFailsWithValues_ThenItsMessageHasEachOfThem()
    {
        Checks.Fail("none"u8);
        Checks.Fail("{0}"u8, 1);
        Checks.Fail("{0} {1}"u8, 1, 2);
        Checks.Fail("{0} {1} {2}"u8, 1, 2, 3);
        Checks.Fail("{0} {1} {2} {3}"u8, 1, 2, 3, 4);
        Checks.Fail("{0} {1} {2} {3} {4}"u8, 1, 2, 3, 4, 5);
        Checks.Fail("{0} {1} {2} {3} {4} {5}"u8, 1, 2, 3, 4, 5, 6);

        Assert.Equal(["none", "1", "1 2", "1 2 3", "1 2 3 4", "1 2 3 4 5", "1 2 3 4 5 6"], FailedChecks.Messages);
    }
}
