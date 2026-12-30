// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(GpuDevice))]
public sealed class StudioUiPictureFrameTests : IDisposable
{
    private const int Width = 400;
    private const int Height = 300;

    private static readonly StudioUiWindowOptions FillingOptions = new() { IsFilling = true };
    private static readonly Vector2 AreaPosition = new(1, UiSizes.HeaderHeight);
    private static readonly Vector2 AreaSize = new(Width - 2, Height - UiSizes.HeaderHeight - 1);

    public StudioUiPictureFrameTests()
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
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Width * scale, Height * scale, scale);
        var pixels = StudioUi.PictureFramePixels;
        var picture = GpuDevice.CreateRenderTexture((int)pixels.X, (int)pixels.Y, GpuFormat.Rgba8Srgb).Value;

        _ = Show(picture, StudioUiPictureState.Live);

        var image = Assert.Single(GetQuads(), static quad => quad.Kind == UiQuadKind.Image);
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
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Width, Height, 1);

        _ = Show(default, state);

        var mark = Assert.Single(GetQuads(), static quad => quad.ShapeBottomRight - quad.ShapeTopLeft == new Vector2(8, 8));
        Vector4[] fills = [default, Ui.Colors.Success, Ui.Colors.Warning];
        Assert.Equal(fills[color], mark.Color);
        Assert.Equal(state == StudioUiPictureState.NotRunning ? 1 : 0, mark.BorderWidth);
        Assert.Equal(state == StudioUiPictureState.Paused ? 1 : 4, mark.CornerRadii.X);
    }

    [Fact]
    public void GivenNoPicture_WhenItsActionIsClicked_ThenItIsPressedOnce()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Width, Height, 1);
        var isPressedAtFirst = Show(default, StudioUiPictureState.NotRunning);
        var button = StudioUi.State.WindowLayout.LastItem.Rectangle;
        Click(button.Position + (button.Size / 2));

        StudioUiTestFrame.Begin(Width, Height, 1);
        var isPressed = Show(default, StudioUiPictureState.NotRunning);

        Assert.False(isPressedAtFirst);
        Assert.True(isPressed);
        Assert.InRange(button.Position.X + (button.Size.X / 2), (Width / 2f) - 1, (Width / 2f) + 1);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenAPictureFrameIsInAWindowThatDoesNotFill_ThenItIsAProblem()
    {
        InitializeOrSkip();
        StudioUiTestFrame.Begin(Width, Height, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, new StudioUiWindowOptions { Size = new Vector2(100, 100) }));

        var isPressed = StudioUi.PictureFrame("Game"u8, default, default);
        StudioUi.EndWindow();

        Assert.False(isPressed);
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

    private static UiQuad[] GetQuads()
    {
        return Ui.State.Quads.AsSpan().ToArray();
    }

    private static bool Show(GpuTexture picture, StudioUiPictureState state)
    {
        Assert.True(StudioUi.BeginWindow("Game"u8, FillingOptions));
        var options = new StudioUiPictureFrameOptions
        {
            State = state,
            EmptyText = "It isn't running."u8,
            EmptyAction = "Play"u8
        };
        var isPressed = StudioUi.PictureFrame("Game"u8, picture, options);
        StudioUi.EndWindow();
        return isPressed;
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
