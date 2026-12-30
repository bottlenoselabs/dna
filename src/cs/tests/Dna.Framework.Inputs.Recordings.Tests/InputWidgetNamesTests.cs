// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputWidgetNamesTests
{
    [Fact]
    public void WhenNamesAreTaken_ThenEachNameAndNumberIsTakenInOrder()
    {
        var names = "\"New > solar system\" > [-2] > \"Remove\""u8;

        Assert.True(InputWidgetNames.TryTake(ref names, out var first, out _));
        Assert.True(InputWidgetNames.TryTake(ref names, out var second, out var number));
        Assert.True(InputWidgetNames.TryTake(ref names, out var third, out _));

        Assert.True(first.SequenceEqual("New > solar system"u8));
        Assert.True(second.IsEmpty);
        Assert.Equal(-2, number);
        Assert.True(third.SequenceEqual("Remove"u8));
        Assert.True(names.IsEmpty);
    }

    [Theory]
    [InlineData("\"Window\"", true)]
    [InlineData("[2]", true)]
    [InlineData("\"Window\" > [2] > \"Button\"", true)]
    [InlineData("", false)]
    [InlineData("Window", false)]
    [InlineData("\"Window", false)]
    [InlineData("\"\"", false)]
    [InlineData("[]", false)]
    [InlineData("[2", false)]
    [InlineData("[2x]", false)]
    [InlineData("\"Window\" ", false)]
    [InlineData("\"Window\" > ", false)]
    [InlineData("\"Window\" \"Button\"", false)]
    [InlineData("\"Window\" > Button", false)]
    public void WhenNamesAreChecked_ThenOnlyQuotedNamesAndNumbersWithSeparatorsAreValid(string names, bool isValid)
    {
        Assert.Equal(isValid, InputWidgetNames.AreValid(System.Text.Encoding.UTF8.GetBytes(names)));
    }
}
