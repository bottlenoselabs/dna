// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class DevUiTimelineTests
{
    private const float BarHeight = 28;

    [Theory]
    [InlineData(16.667, "Debug16.7ms60FPS`")]
    [InlineData(8.333, "Debug8.3ms120FPS`")]
    [InlineData(20, "Debug20.0ms,below60FPS50FPS`")]
    [InlineData(33.333, "Debug33.3ms,below60FPS30FPS`")]
    [InlineData(40, "Debug40.0ms,below30FPS25FPS`")]
    public void GivenAClosedMenu_WhenFramesTakeATime_ThenTheBarSaysItAndHowItCompares(double milliseconds, string text)
    {
        InitializeOrSkip();

        ShowForASecond(milliseconds);

        Assert.Equal(text, ReadText());
    }

    [Theory]
    [InlineData(16.667, false, false)]
    [InlineData(20, true, false)]
    [InlineData(40, false, true)]
    public void GivenAClosedMenu_WhenFramesTakeATime_ThenOnlyASlowOneHasAColor(
        double milliseconds,
        bool isWarning,
        bool isError)
    {
        InitializeOrSkip();

        ShowForASecond(milliseconds);

        Assert.Equal(isWarning, HasColor(UiColors.Warning));
        Assert.Equal(isError, HasColor(UiColors.Error));
    }

    [Theory]
    [InlineData(16.667)]
    [InlineData(40)]
    public void GivenAClosedMenu_WhenTheBarIsDrawn_ThenItFitsItsTextInTheTopRightCornerAndNothingIsTimed(double milliseconds)
    {
        InitializeOrSkip();

        ShowForASecond(milliseconds);

        var safeArea = Ui.GetSafeArea(GameArea);
        var bar = FindBarOutline();
        var surface = Assert.Single(FindSurfaces());
        var glyphs = Ui.State.Shapes.Items.ToArray().Where(static quad => UiTestFont.IsGlyph(quad)).ToArray();
        Assert.Equal(safeArea.Position.X + safeArea.Size.X, bar.BottomRight.X);
        Assert.Equal(safeArea.Position.Y, bar.TopLeft.Y);
        Assert.Equal(BarHeight, bar.BottomRight.Y - bar.TopLeft.Y);
        Assert.Equal(bar.TopLeft, surface.TopLeft);
        Assert.Equal(bar.BottomRight, surface.BottomRight);
        Assert.True(HasSurface(UiColors.BackgroundRaised));
        Assert.Equal(bar.BottomRight.X - UiSizes.Space2, FindKeyCap().BottomRight.X, 1f);
        Assert.All(glyphs, glyph => Assert.InRange(glyph.TopLeft.X, bar.TopLeft.X, bar.BottomRight.X));
        Assert.All(glyphs, glyph => Assert.InRange(glyph.BottomRight.X, bar.TopLeft.X, bar.BottomRight.X));
        Assert.False(Profiler.IsRecording);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenABarWithNumbers_WhenAFrameIsSlow_ThenTheNumbersChangeOnlyAFewTimesASecond()
    {
        InitializeOrSkip();
        ShowForASecond(16.667);
        var changeCount = 0;
        var text = ReadText();

        for (var frame = 0; frame < 60; frame++)
        {
            ShowFrameOf(frame % 7 == 0 ? 30 : 16);
            var shown = ReadText();
            changeCount += shown == text ? 0 : 1;
            text = shown;
        }

        Assert.InRange(changeCount, 1, 5);
    }

    [Fact]
    public void WhenTheFirstFrameIsShown_ThenTheBarHasNoNumbersYet()
    {
        InitializeOrSkip();

        ShowFrameOf(16);

        Assert.Equal("Debug`", ReadText());
    }

    [Fact]
    public void GivenFastFramesUnderTheTimeline_WhenItCloses_ThenTheBarHasTheTimeOfTheLastOnes()
    {
        InitializeOrSkip();
        ShowForASecond(40);
        OpenTimeline();
        ShowForASecond(10);

        _ = Down(Key.Grave);
        ShowFrameOf(10);

        Assert.Equal("Debug10.0ms100FPS`", ReadText());
    }

    [Fact]
    public void GivenABar_WhenItIsClicked_ThenTheClickIsTheGames()
    {
        InitializeOrSkip();
        ShowFrameOf(16);
        var bar = FindBarOutline();

        var isUsed = Click((bar.TopLeft + bar.BottomRight) / 2);

        Assert.False(isUsed);
    }

    [Fact]
    public void GivenABar_WhenTheMenuOpens_ThenItIsInTheBarsPlace()
    {
        InitializeOrSkip();
        ShowFrameOf(16);
        var bar = FindBarOutline();

        _ = Down(Key.Grave);
        ShowFrameOf(16);

        var menu = FindMenuOutline();
        Assert.Equal(bar.TopLeft.Y, menu.TopLeft.Y);
        Assert.Equal(bar.BottomRight.X, menu.BottomRight.X);
        Assert.DoesNotContain(Ui.State.Shapes.Items.ToArray(), quad => quad.BorderWidth > 0 && quad.BottomRight - quad.TopLeft == bar.BottomRight - bar.TopLeft);
    }

    [Fact]
    public void GivenANarrowScreen_WhenTheBarIsDrawn_ThenItStaysInTheSafeArea()
    {
        InitializeOrSkip();
        ShowForASecond(40);
        var gameArea = new GpuViewport { Size = new Vector2(150, Height) };

        UiTestFrame.Begin(150, Height, 1);
        DevUi.Show(gameArea);

        var bar = FindBarOutline();
        var safeArea = Ui.GetSafeArea(gameArea);
        Assert.Equal(MathF.Round(safeArea.Position.X), bar.TopLeft.X);
        Assert.Equal(MathF.Round(safeArea.Position.X + safeArea.Size.X), bar.BottomRight.X);
    }

    private static void ShowForASecond(double milliseconds)
    {
        for (var time = 0.0; time < 1000; time += milliseconds)
        {
            ShowFrameOf(milliseconds);
        }
    }

    private static void ShowFrameOf(double milliseconds)
    {
        ProfiledFrames.MarkNext();
        Ui.BeginFrame(
            Width,
            Height,
            1,
            TimeSpan.FromMilliseconds(milliseconds));
        DevUi.Show(GameArea);
    }

    private static Shape FindBarOutline()
    {
        return Assert.Single(Ui.State.Shapes.Items.ToArray(), static quad => quad.BorderColor == UiColors.BorderStrong && quad.BottomRight.Y - quad.TopLeft.Y == BarHeight);
    }

    private static Shape FindKeyCap()
    {
        const float KeySize = 16;
        return Assert.Single(Ui.State.Shapes.Items.ToArray(), static quad => quad.BorderColor == UiColors.BorderStrong && quad.BottomRight.Y - quad.TopLeft.Y == KeySize);
    }

    private static void AssertOnlyTheBarIsShown()
    {
        _ = FindBarOutline();
        _ = Assert.Single(FindSurfaces());
        Assert.StartsWith("Debug", ReadText(), StringComparison.Ordinal);
        Assert.EndsWith("`", ReadText(), StringComparison.Ordinal);
    }
}
