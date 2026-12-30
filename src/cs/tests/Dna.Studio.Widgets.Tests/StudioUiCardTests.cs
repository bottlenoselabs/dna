// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiCardTests : IDisposable
{
    private const int Size = 256;
    private const float ContentLeft = 22;
    private const float ContentTop = 50;
    private const float ContentWidth = 212;
    private const float Padding = 8;
    private const float CardHeight = (Padding * 2) + UiTextStyles.LabelLineHeight;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    public StudioUiCardTests()
    {
        LogMessages.Capture();
    }

    private static UiRectangle LastItem => StudioUi.State.WindowLayout.LastItem.Rectangle;

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        GpuDevice.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAWidgetIsInACard_ThenItIsInsetAndTheNextIsUnderTheCard()
    {
        InitializeOrSkip();
        BeginWindow();

        StudioUi.BeginCard(0);
        StudioUi.Text("Inside"u8);
        var inside = LastItem.Position;
        var height = StudioUi.EndCard();
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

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

        StudioUi.BeginCard(0);
        _ = StudioUi.WideButton("Wide"u8);
        var layout = StudioUi.State.WindowLayout;
        _ = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(ContentWidth - (Padding * 2), layout.ContentWidth - layout.Indent);
        Assert.Equal(ContentWidth, StudioUi.State.WindowLayout.ContentWidth);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(CardHeight, 1)]
    public void GivenACardsHeight_WhenItIsShown_ThenItsGroundIsDrawnOnceItIsKnown(float height, int groundCount)
    {
        InitializeOrSkip();
        BeginWindow();
        var quadCount = Ui.State.Quads.Count;

        StudioUi.BeginCard(height);
        var drawnCount = Ui.State.Quads.Count - quadCount;
        _ = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(groundCount, drawnCount);
    }

    [Fact]
    public void GivenACard_WhenTheWindowEndsBeforeIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();

        StudioUi.BeginCard(0);
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.False(StudioUi.State.WindowLayout.IsInCard);
    }

    [Fact]
    public void GivenACard_WhenAnotherBeginsInIt_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();
        StudioUi.BeginCard(0);

        StudioUi.BeginCard(0);
        _ = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenAWiderTextAboveACard_WhenTheCardEnds_ThenTheContentIsAsWideAsTheText()
    {
        InitializeOrSkip();
        BeginWindow();
        StudioUi.Text("A text above the card"u8);
        var text = LastItem;

        StudioUi.BeginCard(0);
        StudioUi.Text("In"u8);
        _ = StudioUi.EndCard();
        var contentRight = StudioUi.State.WindowLayout.ContentMax.X;
        StudioUi.EndWindow();

        Assert.Equal(text.Position.X + text.Size.X, contentRight);
    }

    [Fact]
    public void GivenACard_WhenTheNextWidgetIsPutOnItsLine_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();
        StudioUi.BeginCard(0);
        StudioUi.Text("In"u8);
        _ = StudioUi.EndCard();

        StudioUi.SameLine();
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenACardEndsWithoutABeginning_ThenItIsAProblem()
    {
        InitializeOrSkip();
        BeginWindow();

        var height = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(0, height);
        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGapIsBetweenTwoTexts_ThenThereIsMoreRoomThanWithoutIt()
    {
        InitializeOrSkip();
        BeginWindow();

        StudioUi.Text("Above"u8);
        StudioUi.Gap();
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

        Assert.Equal(ContentTop + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 3), under.Y);
    }

    private static void BeginWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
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
