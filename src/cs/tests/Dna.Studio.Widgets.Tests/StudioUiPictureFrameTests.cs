// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(Gpu))]
public sealed class StudioUiPictureFrameTests : IDisposable
{
    private const int Width = 400;
    private const int Height = 300;
    private const int FootHeight = 25;

    private static readonly StudioUiWindowOptions FillingOptions = new() { IsFilling = true };
    private static readonly Vector2 AreaPosition = new(1, UiSizes.HeaderHeight);
    private static readonly Vector2 AreaSize = new(Width - 2, Height - UiSizes.HeaderHeight - 1 - FootHeight);

    public StudioUiPictureFrameTests()
    {
        LogMessages.Capture();
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
        LogMessages.Release();
    }

    [Theory]
    [InlineData(200, 100, 0, 25, 100, 50)]
    [InlineData(50, 100, 25, 0, 50, 100)]
    [InlineData(10, 10, 0, 0, 100, 100)]
    public void WhenAPictureIsFitted_ThenItKeepsItsShapeInTheMiddle(
        int width,
        int height,
        float left,
        float top,
        float fittedWidth,
        float fittedHeight)
    {
        var area = new UiRectangle
        {
            Position = new Vector2(5, 7),
            Size = new Vector2(100, 100)
        };

        var fitted = StudioUi.FitPicture(area, width, height);

        Assert.Equal(new Vector2(5 + left, 7 + top), fitted.Position);
        Assert.Equal(new Vector2(fittedWidth, fittedHeight), fitted.Size);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void WhenAPictureHasTheFramesPixels_ThenItFillsTheFrameUnderItsHeader(int scale)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width * scale, Height * scale, scale);
        var pixels = StudioUi.PictureFramePixels;
        var picture = Gpu.CreateRenderTexture((int)pixels.X, (int)pixels.Y, GpuPixelFormat.Rgba8Srgb).Value;

        _ = Show(picture, StudioUiPictureState.Live);

        var image = Assert.Single(GetQuads(), static quad => quad.Kind == ShapeKind.Image);
        Assert.Equal(AreaSize * scale, pixels);
        Assert.Equal(AreaPosition * scale, image.TopLeft);
        Assert.Equal((AreaPosition + AreaSize) * scale, image.BottomRight);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(StudioUiPictureState.NotRunning, 0)]
    [InlineData(StudioUiPictureState.Live, 1)]
    [InlineData(StudioUiPictureState.Paused, 2)]
    public void WhenTheStateIsShown_ThenItsMarkHasItsColor(StudioUiPictureState state, int color)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);

        _ = Show(default, state);

        var mark = Assert.Single(GetQuads(), static quad => quad.ShapeBottomRight - quad.ShapeTopLeft == new Vector2(8, 8));
        Color[] fills = [default, Ui.Colors.Success, Ui.Colors.Warning];
        Assert.Equal(fills[color], mark.Color);
        Assert.Equal(state == StudioUiPictureState.NotRunning ? 1 : 0, mark.BorderWidth);
        Assert.Equal(state == StudioUiPictureState.Paused ? 1 : 4, mark.CornerRadii.X);
    }

    [Fact]
    public void GivenNoPicture_WhenItsActionIsClicked_ThenItIsPressedOnce()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        var actionAtFirst = Show(default, StudioUiPictureState.NotRunning);
        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        Click(button.Position + (button.Size / 2));

        StudioUiTestFrame.Begin(Width, Height, 1);
        var action = Show(default, StudioUiPictureState.NotRunning);

        Assert.Equal(StudioUiPictureAction.None, actionAtFirst);
        Assert.Equal(StudioUiPictureAction.Start, action);
        Assert.InRange(button.Position.X + (button.Size.X / 2), (Width / 2f) - 1, (Width / 2f) + 1);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false, StudioUiPictureAction.TakeControl)]
    [InlineData(true, StudioUiPictureAction.None)]
    public void GivenAPicture_WhenItsControlButtonIsClicked_ThenControlIsOnlyTaken(bool hasControl, StudioUiPictureAction expected)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var picture = Gpu.CreateRenderTexture(160, 90, GpuPixelFormat.Rgba8Srgb).Value;
        StudioUiTestFrame.Begin(Width, Height, 1);
        var actionAtFirst = Show(
            picture,
            StudioUiPictureState.Live,
            hasControl,
            out _);
        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        Click(button.Position + (button.Size / 2));

        StudioUiTestFrame.Begin(Width, Height, 1);
        var action = Show(
            picture,
            StudioUiPictureState.Live,
            hasControl,
            out _);

        Assert.Equal(StudioUiPictureAction.None, actionAtFirst);
        Assert.Equal(expected, action);
        Assert.Equal(Width - UiSizes.Space1, button.Position.X + button.Size.X, 1f);
        Assert.InRange(button.Position.Y, 0, UiSizes.HeaderHeight - button.Size.Y);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(false, 0.5f, StudioUiPictureAction.Click)]
    [InlineData(true, 0.5f, StudioUiPictureAction.None)]
    [InlineData(false, 1.1f, StudioUiPictureAction.None)]
    public void WhenThePictureIsClicked_ThenOnlyStudioInControlSeesItAndOnlyInsideThePicture(
        bool hasControl,
        float shareDown,
        StudioUiPictureAction expected)
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var picture = Gpu.CreateRenderTexture(160, 90, GpuPixelFormat.Rgba8Srgb).Value;
        StudioUiTestFrame.Begin(Width, Height, 1);
        _ = Show(
            picture,
            StudioUiPictureState.Live,
            hasControl,
            out var area);
        Click(area.Position + (area.Size * new Vector2(0.5f, shareDown)));

        StudioUiTestFrame.Begin(Width, Height, 1);
        var action = Show(
            picture,
            StudioUiPictureState.Live,
            hasControl,
            out _);

        Assert.Equal(expected, action);
    }

    [Fact]
    public void WhenTheGameTakesControl_ThenTheFrameIsOutlinedAndItsPictureDoesNotMove()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var picture = Gpu.CreateRenderTexture(160, 90, GpuPixelFormat.Rgba8Srgb).Value;
        StudioUiTestFrame.Begin(Width, Height, 1);
        _ = Show(
            picture,
            StudioUiPictureState.Live,
            false,
            out var areaBefore);
        var outlinesBefore = CountOutlines();
        var feetBefore = CountFeet();

        StudioUiTestFrame.Begin(Width, Height, 1);
        _ = Show(
            picture,
            StudioUiPictureState.Live,
            true,
            out var area);

        Assert.Equal((0, 1), (outlinesBefore, CountOutlines()));
        Assert.Equal((0, 1), (feetBefore, CountFeet()));
        Assert.Equal(new Vector2(Width - 2, (Width - 2) * 90 / 160f), area.Size);
        var outline = Assert.Single(GetQuads(), IsOutline);
        Assert.Equal((outline.ShapeTopLeft, outline.ShapeBottomRight), (outline.TopLeft, outline.BottomRight));
        Assert.Equal((areaBefore.Position, areaBefore.Size), (area.Position, area.Size));
        Assert.True(area.Position.Y + area.Size.Y <= Height - FootHeight);
    }

    [Fact]
    public void WhenTheTitleIsLongerThanTheHeader_ThenItEndsBeforeTheControlButton()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var picture = Gpu.CreateRenderTexture(160, 90, GpuPixelFormat.Rgba8Srgb).Value;
        StudioUiTestFrame.Begin(Width, Height, 1);
        Assert.True(StudioUi.BeginWindow("Game"u8, FillingOptions));

        _ = StudioUi.PictureFrame(
            "A title that is far too long to fit in the header of a frame that is only this wide"u8,
            picture,
            default,
            out _);
        StudioUi.EndWindow();

        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        var glyphs = GetQuads().Where(static quad => UiTestFont.IsGlyph(quad)).ToArray();
        Assert.Contains(glyphs, quad => quad.BottomRight.X > button.Position.X - button.Size.Y && quad.BottomRight.X <= button.Position.X);
        Assert.DoesNotContain(glyphs, quad => quad.TopLeft.X < button.Position.X && quad.BottomRight.X > button.Position.X);
        Assert.Equal("Takecontrol".Length, glyphs.Count(quad => quad.TopLeft.X >= button.Position.X));
    }

    [Fact]
    public void WhenACapturedFrameIsShown_ThenItsPictureKeepsItsShapeUnderTheHeaderAndTheNextWidgetIsBelow()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        var picture = Gpu.CreateRenderTexture(160, 80, GpuPixelFormat.Rgba8Srgb).Value;
        StudioUiTestFrame.Begin(Width, Height, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, new StudioUiWindowOptions { Size = new Vector2(300, 280) }));
        var options = new StudioUiPictureFrameOptions
        {
            State = StudioUiPictureState.Captured,
            StateNote = "12:04:11"u8
        };

        StudioUi.CapturedFrame(
            "Game"u8,
            picture,
            100,
            options);
        var frame = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.Text("Next"u8);
        var next = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.EndWindow();

        var image = Assert.Single(GetQuads(), static quad => quad.Kind == ShapeKind.Image);
        Assert.Equal(new Vector2(200, 100), image.BottomRight - image.TopLeft);
        Assert.Equal(frame.Position.Y + UiSizes.HeaderHeight, image.TopLeft.Y);
        Assert.Equal(frame.Position.X + (frame.Size.X / 2), (image.TopLeft.X + image.BottomRight.X) / 2);
        Assert.True(next.Position.Y >= frame.Position.Y + frame.Size.Y);
        var mark = Assert.Single(GetQuads(), static quad => quad.ShapeBottomRight - quad.ShapeTopLeft == new Vector2(8, 8));
        Assert.Equal((Ui.Colors.Text, 1), (mark.Color, mark.CornerRadii.X));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAPictureFrameIsInAWindowThatDoesNotFill_ThenItIsAProblem()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(Width, Height, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, new StudioUiWindowOptions { Size = new Vector2(100, 100) }));

        var action = StudioUi.PictureFrame(
            "Game"u8,
            default,
            default,
            out _);
        StudioUi.EndWindow();

        Assert.Equal(StudioUiPictureAction.None, action);
        _ = Assert.Single(LogMessages.Messages);
    }

    private static void Click(Vector2 position)
    {
        Send(InputEventType.MouseMove, position);
        Send(InputEventType.MouseButtonDown, position);
        Send(InputEventType.MouseButtonUp, position);
    }

    private static void Send(InputEventType type, Vector2 position)
    {
        var mouse = new InputEvent
        {
            Type = type,
            MouseButton = MouseButton.Left,
            MousePosition = position
        };
        _ = Ui.HandleEvent(mouse);
    }

    private static int CountOutlines()
    {
        return GetQuads().Count(IsOutline);
    }

    private static int CountFeet()
    {
        return GetQuads().Count(static quad => quad.TopLeft.Y == Height - FootHeight - 1 && quad.Color == Ui.Colors.BackgroundPanel);
    }

    private static bool IsOutline(Shape quad)
    {
        return quad.BorderWidth == UiSizes.FocusWidth && quad.BorderColor == Ui.Colors.Accent;
    }

    private static Shape[] GetQuads()
    {
        return Ui.State.Shapes.Items.ToArray();
    }

    private static StudioUiPictureAction Show(GpuTexture picture, StudioUiPictureState state)
    {
        return Show(
            picture,
            state,
            false,
            out _);
    }

    private static StudioUiPictureAction Show(
        GpuTexture picture,
        StudioUiPictureState state,
        bool hasControl,
        out UiRectangle pictureArea)
    {
        Assert.True(StudioUi.BeginWindow("Game"u8, FillingOptions));
        var options = new StudioUiPictureFrameOptions
        {
            State = state,
            HasControl = hasControl,
            EmptyText = "It isn't running."u8,
            EmptyAction = "Play"u8
        };
        var action = StudioUi.PictureFrame(
            "Game"u8,
            picture,
            options,
            out pictureArea);
        StudioUi.EndWindow();
        return action;
    }
}
