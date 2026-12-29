// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiCardTests : IDisposable
{
    private const int Size = 256;
    private const float ContentLeft = 22;
    private const float ContentTop = 50;
    private const float ContentWidth = 212;
    private const float Padding = 8;
    private const float CardHeight = (Padding * 2) + UiTextStyles.LabelLineHeight;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    public EditorUiCardTests()
    {
        LogMessages.Capture();
    }

    private static UiRectangle LastItem => EditorUi.State.WindowLayout.LastItem.Rectangle;

    public void Dispose()
    {
        EditorUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAWidgetIsInACard_ThenItIsInsetAndTheNextIsUnderTheCard()
    {
        InitializeOrSkip();
        BeginWindow();

        EditorUi.BeginCard(0);
        EditorUi.Text("Inside"u8);
        var inside = LastItem.Position;
        var height = EditorUi.EndCard();
        EditorUi.Text("Under"u8);
        var under = LastItem.Position;
        EditorUi.EndWindow();

        Assert.Equal(new Vector2(ContentLeft + Padding, ContentTop + Padding), inside);
        Assert.Equal(CardHeight, height);
        Assert.Equal(new Vector2(ContentLeft, ContentTop + CardHeight + UiSizes.Space1), under);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAWideButtonIsInACard_ThenTheCardIsPaddedOnBothSides()
    {
        InitializeOrSkip();
        BeginWindow();

        EditorUi.BeginCard(0);
        _ = EditorUi.WideButton("Wide"u8);
        var layout = EditorUi.State.WindowLayout;
        _ = EditorUi.EndCard();
        EditorUi.EndWindow();

        Assert.Equal(ContentWidth - (Padding * 2), layout.ContentWidth - layout.Indent);
        Assert.Equal(ContentWidth, EditorUi.State.WindowLayout.ContentWidth);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(CardHeight, 1)]
    public void GivenACardsHeight_WhenItIsShown_ThenItsGroundIsDrawnOnceItIsKnown(float height, int groundCount)
    {
        InitializeOrSkip();
        BeginWindow();
        var quadCount = Ui.State.Quads.Count;

        EditorUi.BeginCard(height);
        var drawnCount = Ui.State.Quads.Count - quadCount;
        _ = EditorUi.EndCard();
        EditorUi.EndWindow();

        Assert.Equal(groundCount, drawnCount);
    }

    [Fact]
    public void GivenACard_WhenTheWindowEndsBeforeIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();

        EditorUi.BeginCard(0);
        EditorUi.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.False(EditorUi.State.WindowLayout.IsInCard);
    }

    [Fact]
    public void GivenACard_WhenAnotherBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();
        EditorUi.BeginCard(0);

        EditorUi.BeginCard(0);
        _ = EditorUi.EndCard();
        EditorUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWiderTextAboveACard_WhenTheCardEnds_ThenTheContentIsAsWideAsTheText()
    {
        InitializeOrSkip();
        BeginWindow();
        EditorUi.Text("A text above the card"u8);
        var text = LastItem;

        EditorUi.BeginCard(0);
        EditorUi.Text("In"u8);
        _ = EditorUi.EndCard();
        var contentRight = EditorUi.State.WindowLayout.ContentMax.X;
        EditorUi.EndWindow();

        Assert.Equal(text.Position.X + text.Size.X, contentRight);
    }

    [Fact]
    public void GivenACard_WhenTheNextWidgetIsPutOnItsLine_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();
        EditorUi.BeginCard(0);
        EditorUi.Text("In"u8);
        _ = EditorUi.EndCard();

        EditorUi.SameLine();
        EditorUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenACardEndsWithoutABeginning_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();

        var height = EditorUi.EndCard();
        EditorUi.EndWindow();

        Assert.Equal(0, height);
        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGapIsBetweenTwoTexts_ThenThereIsMoreRoomThanWithoutIt()
    {
        InitializeOrSkip();
        BeginWindow();

        EditorUi.Text("Above"u8);
        EditorUi.Gap();
        EditorUi.Text("Under"u8);
        var under = LastItem.Position;
        EditorUi.EndWindow();

        Assert.Equal(ContentTop + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 3), under.Y);
    }

    private static void BeginWindow()
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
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
