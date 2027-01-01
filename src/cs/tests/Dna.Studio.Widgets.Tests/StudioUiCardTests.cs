// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(Gpu))]
public sealed class StudioUiCardTests : IDisposable
{
    private const int Size = 256;
    private const float ContentLeft = 22;
    private const float ContentTop = 50;
    private const float ContentWidth = 212;
    private const float Padding = 8;
    private const float NarrowWidth = 100;
    private const float CardGap = 8;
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
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Fact]
    public void WhenAWidgetIsInACard_ThenItIsInsetAndTheNextIsUnderTheCard()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        var quadCount = Ui.State.Shapes.Count;

        StudioUi.BeginCard(height);
        var drawnCount = Ui.State.Shapes.Count - quadCount;
        _ = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(groundCount, drawnCount);
    }

    [Fact]
    public void GivenACard_WhenTheWindowEndsBeforeIt_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();

        StudioUi.BeginCard(0);
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
        Assert.False(StudioUi.State.WindowLayout.IsInCard);
    }

    [Fact]
    public void GivenACard_WhenAnotherBeginsInIt_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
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
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        StudioUi.BeginCard(0);
        StudioUi.Text("In"u8);
        _ = StudioUi.EndCard();

        StudioUi.SameLine();
        StudioUi.EndWindow();

        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void GivenCardsWithAWidth_WhenTwoFit_ThenTheyAreSideBySideAndTheThirdIsUnderTheTallest()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();

        var first = ShowNarrowCard(1);
        var second = ShowNarrowCard(2);
        var third = ShowNarrowCard(1);
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

        var secondRow = ContentTop + CardHeight + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);
        Assert.Equal(new Vector2(ContentLeft + Padding, ContentTop + Padding), first);
        Assert.Equal(new Vector2(ContentLeft + NarrowWidth + CardGap + Padding, ContentTop + Padding), second);
        Assert.Equal(new Vector2(ContentLeft + Padding, secondRow + Padding), third);
        Assert.Equal(new Vector2(ContentLeft, secondRow + CardHeight + UiSizes.Space1), under);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenATallCardBesideALowOne_WhenAWidgetFollows_ThenItIsUnderTheTallOne()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();

        _ = ShowNarrowCard(2);
        _ = ShowNarrowCard(1);
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

        Assert.Equal(ContentTop + CardHeight + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2), under.Y);
    }

    [Fact]
    public void GivenATallCardInTheFrameBefore_WhenItIsLower_ThenTheNextWidgetMovesUp()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        _ = ShowNarrowCard(4);
        StudioUi.EndWindow();
        BeginWindow();

        _ = ShowNarrowCard(1);
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

        Assert.Equal(ContentTop + CardHeight + UiSizes.Space1, under.Y);
    }

    [Fact]
    public void GivenAWindowWhereTheCardsOfAnotherEnd_WhenItHasACard_ThenTheCardIsAtItsLeft()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        _ = ShowNarrowCard(1);
        StudioUi.EndWindow();
        var options = new StudioUiWindowOptions
        {
            Position = WindowOptions.Position + new Vector2(0, CardHeight + UiSizes.Space1),
            Size = WindowOptions.Size
        };
        Assert.True(StudioUi.BeginWindow("Other"u8, options));

        var card = ShowNarrowCard(1);
        StudioUi.EndWindow();

        Assert.Equal(ContentLeft + Padding, card.X);
    }

    [Fact]
    public void GivenACardWithAWidth_WhenAWidgetIsUnderIt_ThenTheNextCardIsUnderTheWidget()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        _ = ShowNarrowCard(1);
        StudioUi.Text("Between"u8);
        var bottom = LastItem.Position.Y + LastItem.Size.Y;

        var next = ShowNarrowCard(1);
        StudioUi.EndWindow();

        Assert.Equal(new Vector2(ContentLeft + Padding, bottom + UiSizes.Space1 + Padding), next);
    }

    [Fact]
    public void GivenACardWithAWidth_WhenAWideButtonIsInIt_ThenItIsPaddedOnBothSides()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        _ = ShowNarrowCard(1);

        StudioUi.BeginCard(new StudioUiCardOptions { Width = NarrowWidth });
        _ = StudioUi.WideButton("Wide"u8);
        var button = LastItem;
        _ = StudioUi.EndCard();
        var layout = StudioUi.State.WindowLayout;
        StudioUi.EndWindow();

        Assert.Equal(ContentLeft + NarrowWidth + CardGap + Padding, button.Position.X);
        Assert.Equal(NarrowWidth - (Padding * 2), button.Size.X);
        Assert.Equal(ContentWidth, layout.ContentWidth);
        Assert.Equal(0, layout.Indent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenACardIsSelected_ThenOnlyItHasABorder(bool isSelected)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();
        var options = new StudioUiCardOptions
        {
            Height = CardHeight,
            IsSelected = isSelected
        };

        StudioUi.BeginCard(options);
        var ground = Ui.State.Shapes.Items[Ui.State.Shapes.Count - 1];
        _ = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(isSelected, ground.BorderWidth > 0);
    }

    [Fact]
    public void WhenACardEndsWithoutABeginning_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();

        var height = StudioUi.EndCard();
        StudioUi.EndWindow();

        Assert.Equal(0, height);
        Assert.Single(LogMessages.Messages);
    }

    [Fact]
    public void WhenAGapIsBetweenTwoTexts_ThenThereIsMoreRoomThanWithoutIt()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        BeginWindow();

        StudioUi.Text("Above"u8);
        StudioUi.Gap();
        StudioUi.Text("Under"u8);
        var under = LastItem.Position;
        StudioUi.EndWindow();

        Assert.Equal(ContentTop + UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 3), under.Y);
    }

    private static Vector2 ShowNarrowCard(int lineCount)
    {
        StudioUi.BeginCard(new StudioUiCardOptions { Width = NarrowWidth });
        StudioUi.Text("In"u8);
        var first = LastItem.Position;
        for (var line = 1; line < lineCount; line++)
        {
            StudioUi.Text("In"u8);
        }

        _ = StudioUi.EndCard();
        return first;
    }

    private static void BeginWindow()
    {
        StudioUiTestFrame.Begin(Size, Size, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
    }
}
