// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class DisplayClipboardTests : IDisposable
{
    public void Dispose()
    {
        Display.Copied = default;
    }

    [Fact]
    public void GivenACopiedText_WhenAShorterOneIsCopied_ThenTheOldTextIsGone()
    {
        Display.Copy("a longer text"u8);

        Display.Copy("short"u8);

        Assert.True(Display.Copied.IsCopied);
        Assert.Equal("short", ReadCopied());
    }

    [Fact]
    public void WhenATooLongTextIsCopied_ThenItIsCutBetweenCharacters()
    {
        var text = new string('a', DisplayCopiedText.SizeBytes - 1) + "éb";

        Display.Copy(Encoding.UTF8.GetBytes(text));

        Assert.Equal(text[..^2], ReadCopied());
    }

    private static string ReadCopied()
    {
        ref var copied = ref Display.Copied;
        return Encoding.UTF8.GetString(((ReadOnlySpan<byte>)copied.Text)[..copied.TextLength]);
    }
}
