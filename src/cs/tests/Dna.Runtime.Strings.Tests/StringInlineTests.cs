// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class StringInlineTests
{
    [Fact]
    public void WhenAnInlineStringIsMadeFromAU8Literal_ThenItHasItsText()
    {
        StringInline text = "Ship"u8;

        Assert.True(text == new StringInline("Ship"u8));
        Assert.True(text == StringInline.FromReadOnlySpan("Ship"u8));
    }

    [Fact]
    public void GivenAnInlineString_WhenTextIsAppended_ThenItIsAtItsEnd()
    {
        var text = new StringInline("Ship"u8);

        Assert.True(text.AppendFormat(" {0}"u8, 7));
        Assert.True(text.Append(" of"u8));

        Assert.Equal("Ship 7 of", Utf8Strings.ToString(text));
        Assert.Equal(StringInline.MaximumLength, text.Capacity);
    }

    [Fact]
    public void WhenAValueIsAppendedWithAFormat_ThenItIsWrittenInThatFormat()
    {
        var text = default(StringInline);

        Assert.True(text.Append(7, "00"u8));

        Assert.Equal("07", Utf8Strings.ToString(text));
    }

    [Fact]
    public void GivenAnInlineString_WhenItIsCleared_ThenItIsEmpty()
    {
        var text = new StringInline("Ship"u8);

        text.Clear();

        Assert.True(text.IsEmpty);
        Assert.True(text == default);
    }
}
