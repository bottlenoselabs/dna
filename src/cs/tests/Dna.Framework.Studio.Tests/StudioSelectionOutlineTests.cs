// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

[Collection(nameof(Gpu))]
public sealed class StudioSelectionOutlineTests : IDisposable
{
    private const int Scale = 2;

    private static readonly GpuViewport GameArea = new()
    {
        Position = new Vector2(100, 40),
        Size = new Vector2(400, 300)
    };

    public StudioSelectionOutlineTests()
    {
        var initialized = Gpu.Initialize(new GpuOptions { IsWithoutGpu = true });
        Assert.SkipWhen(initialized.IsError && initialized.Error.Code == ErrorCode.NotSupported, "This computer has no Metal 4 GPU.");
        Assert.False(initialized.IsError);
        Assert.False(Ui.Initialize(GpuPixelFormat.Rgba8Unorm).IsError);
        UiTestFrame.Begin(800, 600, Scale);
    }

    public void Dispose()
    {
        Ui.Shutdown();
        Gpu.Shutdown();
    }

    [Theory]
    [InlineData(200, 100, 260, 180)]
    [InlineData(228, 138, 232, 142)]
    [InlineData(228, 100, 232, 180)]
    public void WhenAnOutlineIsAdded_ThenItIsAroundWhatIsSelectedAndNeverTooSmallToSee(
        int left,
        int top,
        int right,
        int bottom)
    {
        StudioSelection.AddOutline(new Vector2(left, top), new Vector2(right, bottom), GameArea);

        var outline = Assert.Single(Ui.State.Shapes.Items.ToArray());
        var border = UiSizes.FocusWidth * Scale;
        var smallest = UiSizes.Space2 * Scale;
        var inside = Vector2.Max(new Vector2(right - left, bottom - top), new Vector2(smallest));
        var middle = new Vector2(left + right, top + bottom) / 2;
        Assert.Equal(middle - (inside / 2) - new Vector2(border), outline.ShapeTopLeft);
        Assert.Equal(middle + (inside / 2) + new Vector2(border), outline.ShapeBottomRight);
        Assert.Equal((border, Ui.Colors.Accent, default(Color)), (outline.BorderWidth, outline.BorderColor, outline.Color));
    }

    [Fact]
    public void WhenWhatIsSelectedIsPartlyOutsideTheGame_ThenItsOutlineEndsAtTheEdges()
    {
        StudioSelection.AddOutline(new Vector2(60, 20), new Vector2(600, 400), GameArea);

        var outline = Assert.Single(Ui.State.Shapes.Items.ToArray());
        Assert.Equal(GameArea.Position, outline.TopLeft);
        Assert.Equal(GameArea.Position + GameArea.Size, outline.BottomRight);
    }

    [Fact]
    public void WhenAnOutlineIsAdded_ThenWhatIsAddedNextIsNotClipped()
    {
        StudioSelection.AddOutline(new Vector2(200, 100), new Vector2(260, 180), GameArea);

        Assert.True(Ui.State.Clips.IsEmpty);
    }
}
