// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Runtime.Tests;

public sealed class StringInlineTests
{
    [Fact]
    public void AU8LiteralIsAnInlineString()
    {
        StringInline text = "Ship"u8;

        Assert.True(text == new StringInline("Ship"u8));
        Assert.True(text == StringInline.FromReadOnlySpan("Ship"u8));
    }

    [Fact]
    public void AnInlineStringIsAppendedToAndCleared()
    {
        var text = new StringInline("Ship"u8);

        Assert.True(text.AppendFormat(" {0}"u8, 7));
        Assert.True(text.Append(" of"u8));
        Assert.Equal("Ship 7 of", Utf8Strings.ToString(text));
        Assert.Equal(StringInline.MaximumLength, text.Capacity);
        text.Clear();
        Assert.True(text.IsEmpty);
        Assert.True(text == default);
    }
}
