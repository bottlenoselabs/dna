// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(GpuDevice))]
public sealed class UiTextWrappedTests : IDisposable
{
    private const int Size = 256;
    private const float Room = 212;

    private static readonly UiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    public UiTextWrappedTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void ATextThatFitsIsOneLine()
    {
        InitializeOrSkip();

        var size = Show("A short line"u8, WindowOptions);

        Assert.Equal(new Vector2(Ui.MeasureText("A short line"u8).X, UiTextStyles.LabelLineHeight), size);
    }

    [Fact]
    public void ALongTextBreaksAtItsSpacesAndNoLineIsTooWide()
    {
        InitializeOrSkip();
        var remaining = "The clip couldn't be read again, so it stays as it was until its file is mended"u8;
        var whole = Utf8Strings.ToString(remaining);
        var lines = new List<string>();

        while (!remaining.IsEmpty)
        {
            var line = Ui.TakeWrappedLine(ref remaining, Room);
            Assert.True(Ui.MeasureText(line).X <= Room);
            lines.Add(Utf8Strings.ToString(line));
        }

        Assert.InRange(lines.Count, 2, 5);
        Assert.Equal(whole, string.Join(' ', lines));
    }

    [Fact]
    public void AWordThatJustFitsStaysOnItsLine()
    {
        InitializeOrSkip();
        var remaining = "One two three"u8;

        var line = Ui.TakeWrappedLine(ref remaining, Ui.MeasureText("One two"u8).X);

        Assert.Equal("One two", Utf8Strings.ToString(line));
        Assert.Equal("three", Utf8Strings.ToString(remaining));
    }

    [Fact]
    public void AWordThatIsTooWideBreaksInsideOfItself()
    {
        InitializeOrSkip();
        var word = new string('é', 100);
        var text = Encoding.UTF8.GetBytes(word);
        ReadOnlySpan<byte> remaining = text;
        var joined = string.Empty;

        while (!remaining.IsEmpty)
        {
            joined += Utf8Strings.ToString(Ui.TakeWrappedLine(ref remaining, Room));
        }

        Assert.Equal(word, joined);
    }

    [Theory]
    [InlineData("One\nTwo", 2)]
    [InlineData("One\n\nTwo", 3)]
    [InlineData("", 0)]
    public void ATextKeepsItsOwnLines(string text, int lineCount)
    {
        InitializeOrSkip();

        var size = Show(Encoding.UTF8.GetBytes(text), WindowOptions);

        Assert.Equal(lineCount * UiTextStyles.LabelLineHeight, size.Y);
    }

    [Fact]
    public void ALineEndsEvenWithNoRoomOrWithBytesThatArentText()
    {
        InitializeOrSkip();
        ReadOnlySpan<byte> noRoom = "éb"u8;
        ReadOnlySpan<byte> notText = [0xFF, 0xFF, (byte)'a'];

        _ = Ui.TakeWrappedLine(ref noRoom, 0);
        _ = Ui.TakeWrappedLine(ref notText, Room);

        Assert.Equal(1, noRoom.Length);
        Assert.Equal(2, notText.Length);
    }

    [Fact]
    public void AWindowThatFitsItsContentGrowsInstead()
    {
        InitializeOrSkip();
        var text = "The clip couldn't be read again, so it stays as it was until its file is mended"u8;

        var size = Show(text, default);

        Assert.Equal(new Vector2(Ui.MeasureText(text).X, UiTextStyles.LabelLineHeight), size);
    }

    private static Vector2 Show(ReadOnlySpan<byte> text, in UiWindowOptions options)
    {
        UiTestFrame.Begin(Size, Size, 1);
        Assert.True(Ui.BeginWindow("Test"u8, options));
        Ui.TextWrapped(text);
        var size = Ui.State.WindowLayout.LastItem.Rectangle.Size;
        Ui.EndWindow();
        Assert.Empty(LogMessages.Messages);
        return size;
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
    }
}
