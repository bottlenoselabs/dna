// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class SpanExtensionsTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(100)]
    [InlineData(1001)]
    public void WhenNumbersAreSorted_ThenEachIsKeptAndInOrder(int count)
    {
        var numbers = new int[count];
        var sum = 0L;
        for (var index = 0; index < count; index++)
        {
            numbers[index] = (index * 7919 % 101) - 50;
            sum += numbers[index];
        }

        numbers.AsSpan().Sort();

        for (var index = 0; index < count; index++)
        {
            Assert.True(index == 0 || numbers[index - 1] <= numbers[index]);
            sum -= numbers[index];
        }

        Assert.Equal(0, sum);
    }

    [Theory]
    [InlineData(1, ~0)]
    [InlineData(2, 0)]
    [InlineData(3, ~1)]
    [InlineData(4, 1)]
    [InlineData(6, 2)]
    [InlineData(8, 3)]
    [InlineData(9, ~4)]
    public void WhenANumberIsSearchedFor_ThenItsPlaceIsFound(int number, int place)
    {
        ReadOnlySpan<int> numbers = [2, 4, 6, 8];

        var found = numbers.BinarySearch(number);

        Assert.Equal(place, found);
    }

    [Fact]
    public void GivenNoNumbers_WhenOneIsSearchedFor_ThenItWouldBeTheFirst()
    {
        var numbers = ReadOnlySpan<int>.Empty;

        var found = numbers.BinarySearch(5);

        Assert.Equal(~0, found);
    }

    [Theory]
    [InlineData("abcabc", "bc", 1, 4)]
    [InlineData("abcabc", "abcabc", 0, 0)]
    [InlineData("abcabc", "cb", -1, -1)]
    [InlineData("abc", "abcd", -1, -1)]
    [InlineData("aab", "ab", 1, 1)]
    [InlineData("abc", "", 0, 3)]
    [InlineData("", "a", -1, -1)]
    [InlineData("", "", 0, 0)]
    public void WhenTextIsLookedFor_ThenItsFirstAndLastPlacesAreFound(
        string text,
        string value,
        int first,
        int last)
    {
        var span = text.AsSpan();

        var foundFirst = span.IndexOf(value.AsSpan());
        var foundLast = span.LastIndexOf(value.AsSpan());

        Assert.Equal(first, foundFirst);
        Assert.Equal(last, foundLast);
    }

    [Theory]
    [InlineData("a/b\\c", 1, 3)]
    [InlineData("/", 0, 0)]
    [InlineData("abc", -1, -1)]
    [InlineData("", -1, -1)]
    public void WhenEitherOfTwoCharactersIsLookedFor_ThenTheFirstAndLastAreFound(
        string text,
        int first,
        int last)
    {
        var span = text.AsSpan();

        var foundFirst = span.IndexOfAny('/', '\\');
        var foundLast = span.LastIndexOfAny('/', '\\');

        Assert.Equal(first, foundFirst);
        Assert.Equal(last, foundLast);
    }

    [Theory]
    [InlineData("abc5", 3)]
    [InlineData("0", 0)]
    [InlineData("a9", 1)]
    [InlineData("/:", -1)]
    [InlineData("", -1)]
    public void WhenADigitIsLookedFor_ThenTheEndsOfTheRangeAreInIt(string text, int place)
    {
        var found = text.AsSpan().IndexOfAnyInRange('0', '9');

        Assert.Equal(place, found);
    }

    [Theory]
    [InlineData("abc", "ab", true, false)]
    [InlineData("abc", "bc", false, true)]
    [InlineData("abc", "abc", true, true)]
    [InlineData("abc", "abcd", false, false)]
    [InlineData("abc", "", true, true)]
    [InlineData("", "", true, true)]
    public void WhenTheEndsOfTextAreCompared_ThenTheyMatchOnlyWhatIsThere(
        string text,
        string value,
        bool isStart,
        bool isEnd)
    {
        var span = text.AsSpan();

        var starts = span.StartsWith(value.AsSpan());
        var ends = span.EndsWith(value.AsSpan());

        Assert.Equal(isStart, starts);
        Assert.Equal(isEnd, ends);
    }

    [Theory]
    [InlineData("abc", "abc", 3, 0)]
    [InlineData("abc", "abd", 2, -1)]
    [InlineData("b", "abc", 0, 1)]
    [InlineData("ab", "abc", 2, -1)]
    [InlineData("abc", "ab", 2, 1)]
    [InlineData("", "", 0, 0)]
    public void WhenTwoTextsAreCompared_ThenTheFirstDifferenceDecides(
        string text,
        string other,
        int commonLength,
        int order)
    {
        var span = text.AsSpan();

        var length = span.CommonPrefixLength(other.AsSpan());
        var found = span.SequenceCompareTo(other.AsSpan());
        var isEqual = span.SequenceEqual(other.AsSpan());

        Assert.Equal(commonLength, length);
        Assert.Equal(order, Math.Sign(found));
        Assert.Equal(order == 0, isEqual);
    }

    [Theory]
    [InlineData("  ab ", 2, 2)]
    [InlineData("a b", 0, 3)]
    [InlineData("a", 0, 1)]
    [InlineData("   ", 3, 0)]
    [InlineData("", 0, 0)]
    public void WhenSpacesAreTrimmed_ThenOnlyTheOnesAtTheEndsAreGone(
        string text,
        int start,
        int length)
    {
        var span = text.AsSpan();

        var trimmed = span.Trim(' ');
        var trimmedStart = span.TrimStart(' ');
        var trimmedOfAny = span.Trim([' ', '\t']);

        Assert.Equal(length, trimmed.Length);
        Assert.Equal(text.Length - start, trimmedStart.Length);
        Assert.True(trimmed.SequenceEqual(trimmedOfAny));
    }

    [Fact]
    public void WhenANumberIsReplaced_ThenEveryOneOfItIs()
    {
        int[] numbers = [1, 2, 1, 3, 1];

        numbers.AsSpan().Replace(1, 4);

        ReadOnlySpan<int> replaced = numbers;
        Assert.Equal(3, replaced.Count(4));
        Assert.False(replaced.Contains(1));
        Assert.True(replaced.StartsWith(4));
        Assert.True(replaced.EndsWith(4));
    }
}
