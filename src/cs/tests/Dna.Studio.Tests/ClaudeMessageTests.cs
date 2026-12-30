// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;
using System.Text.Json;
using bottlenoselabs.Dna.Framework.Tests;

namespace bottlenoselabs.Dna.Studio.Tests;

[Collection(nameof(AppSharedState))]
public sealed class ClaudeMessageTests
{
    public ClaudeMessageTests()
    {
        TestMemory.InitializeShared();
    }

    [Theory]
    [InlineData("Hello")]
    [InlineData("")]
    [InlineData("\"a\" \\ b\n\tc\u0001\u007f 🌍")]
    public void WhenAMessageIsWritten_ThenItIsOneLineWithItsText(string text)
    {
        var message = Write(text, []);

        Assert.Equal(message.Length - 1, message.IndexOf('\n', StringComparison.Ordinal));
        var content = Assert.Single(ReadContent(message));
        Assert.Equal(text, content.GetProperty("text").GetString());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(767)]
    [InlineData(768)]
    [InlineData(769)]
    public void GivenAPicture_WhenAMessageIsWritten_ThenThePictureComesBeforeItsText(int length)
    {
        var png = new byte[length];
        for (var i = 0; i < length; i++)
        {
            png[i] = (byte)(255 - (i * 5));
        }

        var content = ReadContent(Write("Hello", png));

        Assert.Equal(["image", "text"], content.Select(static part => part.GetProperty("type").GetString()));
        var source = content[0].GetProperty("source");
        Assert.Equal("image/png", source.GetProperty("media_type").GetString());
        Assert.Equal(Convert.ToBase64String(png), source.GetProperty("data").GetString());
    }

    private static JsonElement[] ReadContent(string message)
    {
        return [.. JsonElement.Parse(message).GetProperty("message").GetProperty("content").EnumerateArray()];
    }

    private static string Write(string text, byte[] png)
    {
        var message = ClaudeMessage.Create(Encoding.UTF8.GetBytes(text).AsSpan(), png);
        var written = Encoding.UTF8.GetString(message.AsUtf8());
        message.Destroy();
        return written;
    }
}
