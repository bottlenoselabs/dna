// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiTextTests : IDisposable
{
    private const int Size = 128;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(8, 8),
        Size = new Vector2(112, 112)
    };

    public EditorUiTextTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        EditorUi.Shutdown();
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
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        var top = EditorUi.State.WindowLayout.Cursor;
        var quadCount = Ui.State.Quads.Count;

        EditorUi.Text("L\nL"u8, style);

        var afterTheText = EditorUi.State.WindowLayout.Cursor;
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
        EditorUi.EndWindow();
    }

    [Theory]
    [InlineData(EditorUiTextColor.Default)]
    [InlineData(EditorUiTextColor.Muted)]
    [InlineData(EditorUiTextColor.Success)]
    [InlineData(EditorUiTextColor.Error)]
    public void WhenTextHasAnIconAndAColor_ThenBothAreInThatColorAndTheIconIsBeforeIt(EditorUiTextColor color)
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;
        var options = new EditorUiTextOptions
        {
            Color = color,
            Icon = UiIcon.Error
        };

        EditorUi.Text("L"u8, options);

        var width = EditorUi.State.WindowLayout.LastItem.Rectangle.Size.X;
        AddExpected(top, color);
        AssertDrawnAsExpected(quadCount);
        Assert.Equal(UiSizes.Icon + UiSizes.Space1 + Ui.MeasureText("L"u8).X, width);
        EditorUi.EndWindow();
    }

    [Fact]
    public void WhenTextIsAsTallAsARow_ThenItAndItsIconAreInTheMiddleOfTheRow()
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;
        var options = new EditorUiTextOptions
        {
            Icon = UiIcon.Error,
            IsRowTall = true
        };

        EditorUi.Text("L"u8, options);

        var height = EditorUi.State.WindowLayout.LastItem.Rectangle.Size.Y;
        AddExpected(top + new Vector2(0, (UiSizes.RowHeight - UiTextStyles.LabelLineHeight) / 2), EditorUiTextColor.Default);
        AssertDrawnAsExpected(quadCount);
        Assert.Equal(UiSizes.RowHeight, height);
        EditorUi.EndWindow();
    }

    [Fact]
    public void WhenWrappedTextHasAnIcon_ThenItsLinesAreBesideTheIcon()
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;
        var options = new EditorUiTextOptions
        {
            Color = EditorUiTextColor.Error,
            Icon = UiIcon.Error
        };

        EditorUi.TextWrapped("L\nL"u8, options);

        AddExpected(top, EditorUiTextColor.Error);
        Ui.AddText(
            top + new Vector2(UiSizes.Icon + UiSizes.Space1, UiTextStyles.LabelLineHeight + 2),
            "L"u8,
            UiColors.Error);
        AssertDrawnAsExpected(quadCount);
        EditorUi.EndWindow();
    }

    [Fact]
    public void GivenALongTextWithAnIcon_WhenItIsWrapped_ThenItStaysInTheWindow()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new EditorUiTextOptions { Icon = UiIcon.Error };
        var contentWidth = EditorUi.State.WindowLayout.ContentWidth;

        EditorUi.TextWrapped("iiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiii"u8, options);

        Assert.InRange(EditorUi.State.WindowLayout.LastItem.Rectangle.Size.X, UiSizes.Icon, contentWidth);
        EditorUi.EndWindow();
    }

    [Fact]
    public void WhenWrappedTextIsInAStyle_ThenItsLinesAreAsHighAsTheStyles()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new EditorUiTextOptions { Style = UiTextStyle.Body };

        EditorUi.TextWrapped("L\nL"u8, options);

        var size = EditorUi.State.WindowLayout.LastItem.Rectangle.Size;
        Assert.Equal(new Vector2(Ui.MeasureText("L"u8, UiTextStyle.Body).X, UiTextStyles.GetLineHeight(UiTextStyle.Body) * 2), size);
        EditorUi.EndWindow();
    }

    [Fact]
    public void WhenOnlyAnIconIsShown_ThenItTakesNoRoomForText()
    {
        InitializeOrSkip();
        _ = BeginWindow();
        var options = new EditorUiTextOptions { Icon = UiIcon.Assistant };

        EditorUi.Text(default, options);

        Assert.Equal(new Vector2(UiSizes.Icon), EditorUi.State.WindowLayout.LastItem.Rectangle.Size);
        EditorUi.EndWindow();
    }

    [Fact]
    public void WhenATagIsShown_ThenItHasABorderAroundMutedText()
    {
        InitializeOrSkip();
        var top = BeginWindow();
        var quadCount = Ui.State.Quads.Count;

        EditorUi.Tag("L"u8);

        var tag = EditorUi.State.WindowLayout.LastItem.Rectangle;
        var border = Ui.State.Quads[quadCount];
        var text = Ui.State.Quads[quadCount + 1];
        Assert.Equal(top, tag.Position);
        Assert.InRange(tag.Size.X, Ui.MeasureText("L"u8, UiTextStyle.Value).X + (UiSizes.Space1 * 2), float.MaxValue);
        Assert.Equal(UiColors.BorderStrong, border.BorderColor);
        Assert.Equal(UiColors.TextMuted, text.Color);
        EditorUi.EndWindow();
    }

    private static Vector2 BeginWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        return EditorUi.State.WindowLayout.Cursor;
    }

    private static void AddExpected(Vector2 top, EditorUiTextColor color)
    {
        var expected = color switch
        {
            EditorUiTextColor.Muted => UiColors.TextMuted,
            EditorUiTextColor.Success => UiColors.Success,
            EditorUiTextColor.Error => UiColors.Error,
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
        Assert.False(EditorUi.Initialize().IsError);
    }
}
