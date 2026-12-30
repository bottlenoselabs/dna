// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiTextTests : IDisposable
{
    private const int Size = 128;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(8, 8),
        Size = new Vector2(112, 112)
    };

    public StudioUiTextTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(UiTextStyle.Label, 2, 16)]
    [InlineData(UiTextStyle.Value, 2, 16)]
    [InlineData(UiTextStyle.Body, 3, 20)]
    [InlineData(UiTextStyle.Heading, 4, 24)]
    [InlineData(UiTextStyle.Display, 2, 32)]
    [InlineData(UiTextStyle.PanelTitle, 2, 16)]
    public void GivenAWindow_WhenTextIsShownInAStyle_ThenEachLineTakesItsLineHeightWithCharactersInTheMiddle(
        UiTextStyle style,
        float spaceAbove,
        float lineHeight)
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        var top = StudioUi.State.WindowLayout.Cursor;
        var quadCount = Ui.State.Quads.Count;

        StudioUi.Text("L\nL"u8, style);

        var afterTheText = StudioUi.State.WindowLayout.Cursor;
        Ui.AddText(
            top + new Vector2(0, spaceAbove),
            "L\nL"u8,
            style,
            UiColors.Text);
        var quads = Ui.State.Quads.AsSpan()[quadCount..];
        Assert.Equal(4, quads.Length);
        Assert.Equal(quads[2].ShapeTopLeft, quads[0].ShapeTopLeft);
        Assert.Equal(quads[3].ShapeTopLeft, quads[1].ShapeTopLeft);
        Assert.Equal(quads[0].ShapeTopLeft + new Vector2(0, lineHeight), quads[1].ShapeTopLeft);
        Assert.Equal(top + new Vector2(0, (2 * lineHeight) + UiSizes.Space1), afterTheText);
        StudioUi.EndWindow();
    }

    [Theory]
    [InlineData(StudioUiTextColor.Default)]
    [InlineData(StudioUiTextColor.Muted)]
    [InlineData(StudioUiTextColor.Success)]
    [InlineData(StudioUiTextColor.Error)]
    public void WhenTextHasAnIconAndAColor_ThenBothAreInThatColorAndTheIconIsBeforeIt(StudioUiTextColor color)
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;
        var options = new StudioUiTextOptions
        {
            Color = color,
            Icon = UiIcon.Error
        };

        StudioUi.Text("L"u8, options);

        var width = StudioUi.State.WindowLayout.LastItem.Rectangle.Size.X;
        AddExpected(top, color);
        AssertDrawnAsExpected(quadCount);
        Assert.Equal(UiSizes.Icon + UiSizes.Space1 + Ui.MeasureText("L"u8).X, width);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenWrappedTextHasAnIcon_ThenItsLinesAreBesideTheIcon()
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;
        var options = new StudioUiTextOptions
        {
            Color = StudioUiTextColor.Error,
            Icon = UiIcon.Error
        };

        StudioUi.TextWrapped("L\nL"u8, options);

        AddExpected(top, StudioUiTextColor.Error);
        Ui.AddText(
            top + new Vector2(UiSizes.Icon + UiSizes.Space1, UiTextStyles.LabelLineHeight + 2),
            "L"u8,
            UiColors.Error);
        AssertDrawnAsExpected(quadCount);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenALongTextWithAnIcon_WhenItIsWrapped_ThenItStaysInTheWindow()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new StudioUiTextOptions { Icon = UiIcon.Error };
        var contentWidth = StudioUi.State.WindowLayout.ContentWidth;

        StudioUi.TextWrapped("iiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiii"u8, options);

        Assert.InRange(StudioUi.State.WindowLayout.LastItem.Rectangle.Size.X, UiSizes.Icon, contentWidth);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenWrappedTextIsInAStyle_ThenItsLinesAreAsHighAsTheStyles()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new StudioUiTextOptions { Style = UiTextStyle.Body };

        StudioUi.TextWrapped("L\nL"u8, options);

        var size = StudioUi.State.WindowLayout.LastItem.Rectangle.Size;
        Assert.Equal(new Vector2(Ui.MeasureText("L"u8, UiTextStyle.Body).X, UiTextStyles.GetLineHeight(UiTextStyle.Body) * 2), size);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenOnlyAnIconIsShown_ThenItTakesNoRoomForText()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new StudioUiTextOptions { Icon = UiIcon.Assistant };

        StudioUi.Text(default, options);

        Assert.Equal(new Vector2(UiSizes.Icon), StudioUi.State.WindowLayout.LastItem.Rectangle.Size);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenATagIsShown_ThenItHasABorderAroundMutedText()
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;

        StudioUi.Tag("L"u8);

        var tag = StudioUi.State.WindowLayout.LastItem.Rectangle;
        var border = Ui.State.Quads[quadCount];
        var text = Ui.State.Quads[quadCount + 1];
        Assert.Equal(top, tag.Position);
        Assert.InRange(tag.Size.X, Ui.MeasureText("L"u8, UiTextStyle.Value).X + (UiSizes.Space1 * 2), float.MaxValue);
        Assert.Equal(UiColors.BorderStrong, border.BorderColor);
        Assert.Equal(UiColors.TextMuted, text.Color);
        StudioUi.EndWindow();
    }

    private static Vector2 BeginWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
        return StudioUi.State.WindowLayout.Cursor;
    }

    private static void AddExpected(Vector2 top, StudioUiTextColor color)
    {
        var expected = color switch
        {
            StudioUiTextColor.Muted => UiColors.TextMuted,
            StudioUiTextColor.Success => UiColors.Success,
            StudioUiTextColor.Error => UiColors.Error,
            _ => UiColors.Text
        };
        var icon = new UiRectangle
        {
            Position = top,
            Size = new Vector2(UiSizes.Icon)
        };
        Ui.AddIcon(icon, UiIcon.Error, expected);
        Ui.AddText(top + new Vector2(UiSizes.Icon + UiSizes.Space1, 2), "L"u8, expected);
    }

    private static void AssertDrawnAsExpected(int quadCount)
    {
        var quads = Ui.State.Quads.AsSpan()[quadCount..];
        var half = quads.Length / 2;
        Assert.InRange(half, 2, int.MaxValue);
        for (var i = 0; i < half; i++)
        {
            Assert.Equal(quads[half + i], quads[i]);
        }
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
