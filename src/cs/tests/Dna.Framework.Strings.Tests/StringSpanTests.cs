// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class StringSpanTests
{
    [Fact]
    public void WhenAStringSpanIsMadeFromAU8Literal_ThenItHasItsText()
    {
        StringSpan text = "Ship"u8;

        Assert.Equal(4, text.Length);
        Assert.False(text.IsEmpty);
        Assert.True(text.AsUtf8().SequenceEqual("Ship"u8));
    }

    [Fact]
    public void WhenADefaultStringSpanIsRead_ThenItIsEmpty()
    {
        var text = default(StringSpan);

        Assert.True(text.IsEmpty);
        Assert.Equal(0, text.Length);
        Assert.True(text == ""u8);
    }

    [Fact]
    public void GivenTheSameTextInOtherMemory_WhenItIsCompared_ThenItIsEqual()
    {
        Span<byte> copy = stackalloc byte[4];
        "Ship"u8.CopyTo(copy);
        StringSpan text = copy;

        Assert.True(text == "Ship"u8);
        Assert.False(text != "Ship"u8);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void GivenTextWithAnotherByte_WhenItIsCompared_ThenItIsNotEqual(int index)
    {
        Span<byte> copy = stackalloc byte[4];
        "Ship"u8.CopyTo(copy);
        copy[index]++;
        StringSpan text = copy;

        Assert.False(text == "Ship"u8);
        Assert.True(text != "Ship"u8);
    }

    [Fact]
    public void GivenAnInlineString_WhenItIsTakenAsAStringSpan_ThenItHasTheTextWithoutTheFreeBytes()
    {
        var inline = new StringInline("Ship"u8);

        StringSpan text = inline;

        Assert.True(text == "Ship"u8);
    }

    [Fact]
    public void GivenAnInlineString_WhenItIsComparedWithAStringSpan_ThenTheirTextIsCompared()
    {
        var inline = new StringInline("Ship"u8);
        StringSpan same = "Ship"u8;
        StringSpan longer = "Ship 0123456789 0123456789 0123456789"u8;

        Assert.True(inline == same);
        Assert.True(same == inline);
        Assert.True(inline != longer);
    }

    [Fact]
    public void GivenAStringSpan_WhenItIsAppendedToAnInlineString_ThenItsTextIsAtTheEnd()
    {
        StringSpan name = "Ship"u8;
        var text = new StringInline(name);

        Assert.True(text.Append(name));
        Assert.True(text.AppendFormat(" {0}"u8, name));

        Assert.Equal("ShipShip Ship", Utf8Strings.ToString(text));
    }
}
