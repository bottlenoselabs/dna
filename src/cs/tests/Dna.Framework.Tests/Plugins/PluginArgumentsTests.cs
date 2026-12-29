// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class PluginArgumentsTests
{
    [Theory]
    [InlineData("", 0, "")]
    [InlineData("  ", 0, "")]
    [InlineData("5", 1, "5")]
    [InlineData("  5   Guard ", 2, "Guard")]
    public void WhenArgumentsAreRead_ThenTheirWordsAreBetweenSpaces(
        string text,
        int count,
        string last)
    {
        var arguments = new PluginArguments(Encoding.UTF8.GetBytes(text));

        Assert.Equal(count, arguments.Count);
        Assert.Equal(last, Utf8Strings.ToString(arguments.GetWord(Math.Max(count - 1, 0)).AsUtf8()));
        Assert.True(arguments.GetWord(count).IsEmpty);
    }

    [Theory]
    [InlineData("a 12", true, 12)]
    [InlineData("a -3 b", true, -3)]
    [InlineData("a", false, 0)]
    [InlineData("a 5x", false, 0)]
    [InlineData("a 99999999999", false, 0)]
    public void WhenAnIntegerIsRead_ThenItIsAWholeWord(
        string text,
        bool isRead,
        int expected)
    {
        var arguments = new PluginArguments(Encoding.UTF8.GetBytes(text));

        Assert.Equal(isRead, arguments.TryGetInteger(1, out var value));
        Assert.Equal(expected, value);
    }
}
