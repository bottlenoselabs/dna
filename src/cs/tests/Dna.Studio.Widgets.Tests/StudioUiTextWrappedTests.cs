// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiTextWrappedTests : IDisposable
{
    private const int Size = 256;
    private const float Room = 212;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    public StudioUiTextWrappedTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        LogMessages.Release();
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
    }

    [Fact]
    public void WhenATextThatFitsIsShown_ThenItIsOneLine()
    {
        InitializeOrSkip();

        var size = Show("A short line"u8, WindowOptions);

        Assert.Equal(new Vector2(Ui.MeasureText("A short line"u8).X, UiTextStyles.LabelLineHeight), size);
    }

    [Fact]
    public void GivenALongText_WhenItsLinesAreTaken_ThenItBreaksAtItsSpacesAndNoLineIsTooWide()
    {
        InitializeOrSkip();
        var remaining = "The clip couldn't be read again, so it stays as it was until its file is mended"u8;
        var whole = Utf8Strings.ToString(remaining);
        var lines = new List<string>();

        while (!remaining.IsEmpty)
        {
            var line = StudioUi.TakeNextLine(
                ref remaining,
                UiTextStyle.Label,
                Room);
            Assert.True(Ui.MeasureText(line).X <= Room);
            lines.Add(Utf8Strings.ToString(line));
        }

        Assert.InRange(lines.Count, 2, 5);
        Assert.Equal(whole, string.Join(' ', lines));
    }

    [Fact]
    public void GivenAWordThatJustFits_WhenItsLineIsTaken_ThenItStaysOnTheLine()
    {
        InitializeOrSkip();
        var remaining = "One two three"u8;

        var line = StudioUi.TakeNextLine(
            ref remaining,
            UiTextStyle.Label,
            Ui.MeasureText("One two"u8).X);

        Assert.Equal("One two", Utf8Strings.ToString(line));
        Assert.Equal("three", Utf8Strings.ToString(remaining));
    }

    [Fact]
    public void GivenAWordThatIsTooWide_WhenItsLinesAreTaken_ThenItBreaksInsideOfItself()
    {
        InitializeOrSkip();
        var word = new string('é', 100);
        var text = Encoding.UTF8.GetBytes(word);
        ReadOnlySpan<byte> remaining = text;
        var joined = string.Empty;

        while (!remaining.IsEmpty)
        {
            var line = StudioUi.TakeNextLine(
                ref remaining,
                UiTextStyle.Label,
                Room);
            Assert.True(Ui.MeasureText(line).X <= Room);
            Assert.True(remaining.IsEmpty || Ui.MeasureText(text.AsSpan(0, line.Length + "é"u8.Length)).X > Room);
            joined += Utf8Strings.ToString(line);
        }

        Assert.Equal(word, joined);
    }

    [Theory]
    [InlineData("One\nTwo", 2)]
    [InlineData("One\n\nTwo", 3)]
    [InlineData("", 0)]
    public void WhenATextWithItsOwnLinesIsShown_ThenItKeepsThem(string text, int lineCount)
    {
        InitializeOrSkip();

        var size = Show(Encoding.UTF8.GetBytes(text), WindowOptions);

        Assert.Equal(lineCount * UiTextStyles.LabelLineHeight, size.Y);
    }

    [Fact]
    public void GivenNoRoom_WhenALineIsTaken_ThenItEndsAfterOneCharacter()
    {
        InitializeOrSkip();
        ReadOnlySpan<byte> noRoom = "éb"u8;

        _ = StudioUi.TakeNextLine(
            ref noRoom,
            UiTextStyle.Label,
            0);

        Assert.Equal(1, noRoom.Length);
    }

    [Fact]
    public void GivenBytesThatAreNotText_WhenALineIsTaken_ThenItEndsAfterOneByte()
    {
        InitializeOrSkip();
        ReadOnlySpan<byte> notText = [0xFF, 0xFF, (byte)'a'];

        _ = StudioUi.TakeNextLine(
            ref notText,
            UiTextStyle.Label,
            Room);

        Assert.Equal(2, notText.Length);
    }

    [Fact]
    public void GivenAWindowThatFitsItsContent_WhenALongTextIsShown_ThenTheTextStaysOnOneLine()
    {
        InitializeOrSkip();
        var text = "The clip couldn't be read again, so it stays as it was until its file is mended"u8;

        var size = Show(text, default);

        Assert.Equal(new Vector2(Ui.MeasureText(text).X, UiTextStyles.LabelLineHeight), size);
    }

    [Fact]
    public void GivenATextLongerThanItsWindow_WhenItIsShown_ThenOnlyTheLinesInSightAreDrawn()
    {
        InitializeOrSkip();
        var word = "word "u8.ToArray();
        var screenful = Enumerable.Repeat(word, 200).SelectMany(bytes => bytes).ToArray();
        var longText = Enumerable.Repeat(word, 2000).SelectMany(bytes => bytes).ToArray();

        _ = Show(screenful, WindowOptions);
        var screenfulCount = Ui.State.Quads.Count;
        var size = Show(longText, WindowOptions);

        Assert.InRange(size.Y, WindowOptions.Size.Y * 10, float.MaxValue);
        Assert.InRange(Ui.State.Quads.Count, 100, screenfulCount + 10);
    }

    [Fact]
    public void GivenALongText_WhenItsWindowIsScrolled_ThenTheLinesInSightAreDrawn()
    {
        InitializeOrSkip();
        var text = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("word ", 2000)));
        _ = Show(text, WindowOptions);
        var countAtTheTop = Ui.State.Quads.Count;
        var mouse = new InputEvent
        {
            Type = InputEventType.MouseMove,
            MousePosition = new Vector2(100, 100)
        };
        var wheel = new InputEvent
        {
            Type = InputEventType.MouseWheel,
            MousePosition = new Vector2(100, 100),
            MouseWheel = new Vector2(0, -20)
        };

        _ = Ui.HandleEvent(mouse);
        _ = Show(text, WindowOptions);
        _ = Ui.HandleEvent(wheel);
        _ = Show(text, WindowOptions);
        _ = Show(text, WindowOptions);

        Assert.NotEqual(0, StudioUi.State.Windows[^1].Scroll);
        Assert.InRange(Ui.State.Quads.Count, countAtTheTop - 40, countAtTheTop + 40);
    }

    [Fact]
    public void GivenAMeasuredText_WhenItOrItsRoomChanges_ThenItIsMeasuredAgain()
    {
        InitializeOrSkip();
        var narrow = WindowOptions with { Size = new Vector2(120, 200) };
        var size = default(StudioUiWrappedSize);

        var first = Show("A line that is a little longer than its window is wide"u8, WindowOptions, ref size);
        size.Size += Vector2.One;
        var kept = Show("A line that is a little longer than its window is wide"u8, WindowOptions, ref size);
        var narrower = Show("A line that is a little longer than its window is wide"u8, narrow, ref size);
        var shorter = Show("A line"u8, narrow, ref size);

        Assert.Equal(first + Vector2.One, kept);
        Assert.InRange(narrower.Y, first.Y + UiTextStyles.LabelLineHeight, float.MaxValue);
        Assert.Equal(UiTextStyles.LabelLineHeight, shorter.Y);
    }

    private static Vector2 Show(ReadOnlySpan<byte> text, in StudioUiWindowOptions options)
    {
        var size = default(StudioUiWrappedSize);
        return Show(text, options, ref size);
    }

    private static Vector2 Show(
        ReadOnlySpan<byte> text,
        in StudioUiWindowOptions options,
        ref StudioUiWrappedSize wrappedSize)
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, options));
        StudioUi.TextWrapped(text, ref wrappedSize);
        var size = StudioUi.State.WindowLayout.LastItem.Rectangle.Size;
        StudioUi.EndWindow();
        Assert.Empty(LogMessages.Messages);
        return size;
    }

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(StudioUi.Initialize().IsError);
    }
}
