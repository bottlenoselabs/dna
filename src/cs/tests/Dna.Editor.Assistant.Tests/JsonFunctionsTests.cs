// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Editor.Assistant.Tests;

public sealed class JsonFunctionsTests
{
    [Theory]
    [InlineData("{\"delta\":{\"content\":\"Hi\"}}", "Hi")]
    [InlineData("{ \"delta\" : { \"role\" : null, \"content\" : \"Hi\" } }", "Hi")]
    [InlineData("{\"choices\":[{\"index\":0,\"delta\":{\"a\":{\"content\":\"no\"},\"content\":\"Hi\"}}]}", "Hi")]
    [InlineData("{\"content\":\"no\",\"delta\":{\"a\":\"content\",\"content\":\"\\\"Hi\\\"\"}}", "\\\"Hi\\\"")]
    public void GivenAnObjectWithText_WhenTheTextIsLookedFor_ThenItIsFound(string json, string expected)
    {
        var text = JsonFunctions.FindText(Encoding.UTF8.GetBytes(json), "delta"u8, "content"u8);

        Assert.Equal(expected, Encoding.UTF8.GetString(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("[DONE]")]
    [InlineData("{\"delta\":{}}")]
    [InlineData("{\"delta\":{\"content\":null}}")]
    [InlineData("{\"delta\":{},\"content\":\"no\"}")]
    [InlineData("{\"delta\":{},\"usage\":{\"content\":\"no\"}}")]
    [InlineData("{\"message\":\"\\\"delta\\\":{\\\"content\\\":\\\"no\\\"}\"}")]
    [InlineData("{\"delta\":{\"a\":\"")]
    [InlineData("{\"delta\":{\"a\":\"\\")]
    [InlineData("\"delta\"")]
    [InlineData("}}}\"content\":\"no\"")]
    public void GivenNoSuchText_WhenItIsLookedFor_ThenNothingIsFound(string json)
    {
        var text = JsonFunctions.FindText(Encoding.UTF8.GetBytes(json), "delta"u8, "content"u8);

        Assert.True(text.IsEmpty);
    }

    [Theory]
    [InlineData("{\"type\":\"result\"}", "result")]
    [InlineData(" {\"a\":{\"type\":\"no\"},\"b\":[{\"type\":\"no\"}],\"type\":\"result\"}", "result")]
    [InlineData("{\"a\":{\"type\":\"no\"}}", "")]
    [InlineData("{\"a\":1}{\"type\":\"no\"}", "")]
    public void GivenNoObjectsName_WhenATextIsLookedFor_ThenOnlyTheOutermostObjectsIsFound(string json, string expected)
    {
        var text = JsonFunctions.FindText(Encoding.UTF8.GetBytes(json), default, "type"u8);

        Assert.Equal(expected, Encoding.UTF8.GetString(text));
    }

    [Theory]
    [InlineData("a\\n\\t\\\"\\\\\\/b", "a\n\t\"\\/b")]
    [InlineData("\\u00e9\\u20AC", "é€")]
    [InlineData("\\ud83c\\udf0d!", "🌍!")]
    [InlineData("\\ud83c!", "\uFFFD!")]
    [InlineData("\\udf0d", "\uFFFD")]
    [InlineData("\\ud83c\\u0041", "\uFFFD")]
    [InlineData("\\u12", "\uFFFD")]
    [InlineData("\\u12zz", "\uFFFDzz")]
    [InlineData("\\u007f\\u0080", "\u007f\u0080")]
    [InlineData("\\u07ff\\u0800", "\u07ff\u0800")]
    [InlineData("\\uffff\\ud800\\udc00", "\uffff\U00010000")]
    [InlineData("\\r\\b\\f", "\r\b\f")]
    [InlineData("\\", "\uFFFD")]
    public void WhenTextIsUnescaped_ThenItIsWhatWasWritten(string escaped, string expected)
    {
        var text = StringFixed.Create(Memory.Allocator, 64);

        var isWhole = JsonFunctions.AppendUnescaped(text, Encoding.UTF8.GetBytes(escaped));

        Assert.True(isWhole);
        Assert.Equal(expected, Encoding.UTF8.GetString(text.AsUtf8()));
        text.Destroy();
    }

    [Fact]
    public void WhenTheTextIsFull_ThenTheRestIsLeftOut()
    {
        var text = StringFixed.Create(Memory.Allocator, 32);
        var escaped = Encoding.UTF8.GetBytes(new string('a', text.Capacity) + "\\n");

        var isWhole = JsonFunctions.AppendUnescaped(text, escaped);

        Assert.False(isWhole);
        Assert.Equal(text.Capacity, text.Length);
        text.Destroy();
    }

    [Fact]
    public void GivenRoomForPartOfACharacter_WhenTextIsUnescaped_ThenTheCharacterIsLeftOut()
    {
        var text = StringFixed.Create(Memory.Allocator, 32);
        var plain = new string('a', text.Capacity - 2);

        var isWhole = JsonFunctions.AppendUnescaped(text, Encoding.UTF8.GetBytes(plain + "€"));

        Assert.False(isWhole);
        Assert.Equal(plain, Encoding.UTF8.GetString(text.AsUtf8()));
        text.Destroy();
    }
}
