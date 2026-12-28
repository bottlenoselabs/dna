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

    private static void InitializeOrSkip()
    {
        var initialized = GpuDevice.Initialize(default);
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuFormat.Rgba8Unorm).IsError);
        Assert.False(EditorUi.Initialize().IsError);
    }
}
