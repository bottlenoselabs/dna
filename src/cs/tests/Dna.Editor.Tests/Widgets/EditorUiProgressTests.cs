// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Tests.Widgets;

[Collection(nameof(GpuDevice))]
public sealed class EditorUiProgressTests : IDisposable
{
    private const int Size = 256;
    private const float ContentWidth = 212;
    private const float BarHeight = 4;
    private const float SpinnerRadius = 6;

    private static readonly EditorUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(236, 200)
    };

    public EditorUiProgressTests()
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

    [Theory]
    [InlineData(0.25, 0, 0.241f)]
    [InlineData(0.7, 0.325f, 0.675f)]
    [InlineData(1.3, 0.904f, 1)]
    public void WhenAProgressBarIsShown_ThenItsFillSlidesOverIt(
        double seconds,
        float expectedLeft,
        float expectedRight)
    {
        InitializeOrSkip();

        var quads = ShowProgressBar(seconds, false);

        var track = quads[0];
        var fill = quads[1];
        var left = (fill.ShapeTopLeft.X - track.ShapeTopLeft.X) / ContentWidth;
        var right = (fill.ShapeBottomRight.X - track.ShapeTopLeft.X) / ContentWidth;
        Assert.Equal(new Vector2(ContentWidth, BarHeight), LastItem.Size);
        Assert.Equal(ContentWidth, track.ShapeBottomRight.X - track.ShapeTopLeft.X);
        Assert.Equal(expectedLeft, left, 0.001f);
        Assert.Equal(expectedRight, right, 0.001f);
        Assert.Empty(LogMessages.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void GivenReducedMotion_WhenAProgressBarIsShown_ThenItHoldsStill(double seconds)
    {
        InitializeOrSkip();

        var quads = ShowProgressBar(seconds, true);

        Assert.Equal(quads[0].ShapeTopLeft, quads[1].ShapeTopLeft);
        Assert.Equal(quads[0].ShapeBottomRight, quads[1].ShapeBottomRight);
        Assert.Equal(UiColors.Accent with { W = 0.5f }, quads[1].Color);
    }

    [Theory]
    [InlineData(0, false, 0, -SpinnerRadius)]
    [InlineData(0.225, false, SpinnerRadius, 0)]
    [InlineData(0.45, false, 0, SpinnerRadius)]
    [InlineData(0.45, true, 0, -SpinnerRadius)]
    public void WhenASpinnerIsShown_ThenItsArcStartsWhereItTurnedTo(
        double seconds,
        bool isMotionReduced,
        float expectedX,
        float expectedY)
    {
        InitializeOrSkip();

        var quads = ShowSpinner(seconds, isMotionReduced);

        var center = GetMiddle(quads[0]);
        var centerToArc = GetMiddle(quads[1]) - center;
        Assert.Equal(expectedX, centerToArc.X, 0.01f);
        Assert.Equal(expectedY, centerToArc.Y, 0.01f);
        Assert.Equal(LastItem.Position + new Vector2(UiSizes.Icon / 2), center);
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void WhenASpinnerIsShown_ThenItsTextIsAfterItOnTheSameLine()
    {
        InitializeOrSkip();

        _ = ShowSpinner(0, false);

        var width = UiSizes.Icon + UiSizes.Space1 + Ui.MeasureText("Thinking..."u8).X;
        Assert.Equal(new Vector2(width, UiTextStyles.LabelLineHeight), LastItem.Size);
    }

    private static Vector2 GetMiddle(in UiQuad quad)
    {
        return (quad.ShapeTopLeft + quad.ShapeBottomRight) / 2;
    }

    private static UiQuad[] ShowProgressBar(double seconds, bool isMotionReduced)
    {
        var quadCount = BeginWindow(seconds, isMotionReduced);
        EditorUi.ProgressBar();
        return EndWindow(quadCount);
    }

    private static UiQuad[] ShowSpinner(double seconds, bool isMotionReduced)
    {
        var quadCount = BeginWindow(seconds, isMotionReduced);
        EditorUi.Spinner("Thinking..."u8);
        return EndWindow(quadCount);
    }

    private static int BeginWindow(double seconds, bool isMotionReduced)
    {
        EditorUiTestFrame.Begin(Size, Size, 1);
        Ui.State.Time = TimeSpan.FromSeconds(seconds);
        Ui.State.IsMotionReduced = isMotionReduced;
        Assert.True(EditorUi.BeginWindow("Test"u8, WindowOptions));
        return Ui.State.Quads.Count;
    }

    private static UiQuad[] EndWindow(int quadCount)
    {
        var quads = Ui.State.Quads.AsSpan()[quadCount..].ToArray();
        EditorUi.EndWindow();
        return quads;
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
