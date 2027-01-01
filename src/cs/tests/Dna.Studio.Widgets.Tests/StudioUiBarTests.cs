// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets.Tests;

[Collection(nameof(Gpu))]
public sealed class StudioUiBarTests : IDisposable
{
    private const float TrackLeft = 126;
    private const float TrackWidth = 200;
    private const float Top = 50;
    private const float BarHeight = 16;

    private static readonly StudioUiWindowOptions WindowOptions = new()
    {
        Position = new Vector2(10, 10),
        Size = new Vector2(328, 200)
    };

    public StudioUiBarTests()
    {
        StudioUiTestFrame.Initialize(isDrawn: false);
        StudioUiTestFrame.Begin(400, 300, 1);
        Assert.True(StudioUi.BeginWindow("Test"u8, WindowOptions));
    }

    public void Dispose()
    {
        StudioUi.Shutdown();
        Ui.Shutdown();
        Gpu.Shutdown();
    }

    [Fact]
    public void WhenABarIsShown_ThenItsPartsFollowEachOtherAndAreAsWideAsTheirShares()
    {
        StudioUi.Bar("Before"u8, [CreatePart(0.5f, StudioUiBarFill.Solid), CreatePart(0.25f, StudioUiBarFill.Bright)], "Text"u8);

        var solid = Assert.Single(FindQuads(Ui.Colors.BorderStrong));
        var bright = Assert.Single(FindQuads(Ui.Colors.Text));
        Assert.Equal((new Vector2(TrackLeft, Top), new Vector2(TrackWidth / 2, BarHeight)), solid);
        Assert.Equal((new Vector2(TrackLeft + (TrackWidth / 2), Top), new Vector2(TrackWidth / 4, BarHeight)), bright);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenAPartIsDashed_ThenItsOutlineStaysInItsPlace()
    {
        StudioUi.Bar("Before"u8, [CreatePart(0.5f, StudioUiBarFill.Solid), CreatePart(0.5f, StudioUiBarFill.Dashed)], "Text"u8);

        var dashes = FindQuads(Ui.Colors.TextMuted);
        Assert.NotEmpty(dashes);
        Assert.Equal(TrackLeft + (TrackWidth / 2), dashes.Min(static dash => dash.Position.X));
        Assert.Equal(TrackLeft + TrackWidth, dashes.Max(static dash => dash.Position.X + dash.Size.X));
        Assert.Equal(Top + BarHeight, dashes.Max(static dash => dash.Position.Y + dash.Size.Y));
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenATinyPart_WhenTheBarIsFull_ThenItIsStillSeenInsideTheTrack()
    {
        StudioUi.Bar("Before"u8, [CreatePart(1, StudioUiBarFill.Solid), CreatePart(0.00001f, StudioUiBarFill.Bright)], "Text"u8);

        var bright = Assert.Single(FindQuads(Ui.Colors.Text));
        Assert.Equal((new Vector2(TrackLeft + TrackWidth - 4, Top), new Vector2(4, BarHeight)), bright);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenAPartOfNothing_WhenTheBarIsShown_ThenItIsNotDrawn()
    {
        StudioUi.Bar("Before"u8, [CreatePart(0, StudioUiBarFill.Solid), CreatePart(0, StudioUiBarFill.Bright)], "Text"u8);

        Assert.Empty(FindQuads(Ui.Colors.BorderStrong));
        Assert.Empty(FindQuads(Ui.Colors.Text));
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenAnIndent_WhenAFullBarIsShown_ThenItStillEndsWithTheWindow()
    {
        StudioUi.Indent();
        StudioUi.Bar("Before"u8, [CreatePart(1, StudioUiBarFill.Solid)], "Text"u8);
        StudioUi.Unindent();

        var (position, size) = Assert.Single(FindQuads(Ui.Colors.BorderStrong));
        Assert.True(position.X > TrackLeft);
        Assert.Equal(TrackLeft + TrackWidth, position.X + size.X);
        StudioUi.EndWindow();
    }

    [Fact]
    public void GivenATextWiderThanTheWindow_WhenABarIsShown_ThenItsTrackIsAsWideAsTheText()
    {
        StudioUi.Bar("Before"u8, [CreatePart(1, StudioUiBarFill.Solid)], "A text that is far too long to fit in a window as narrow as this one"u8);

        var (_, size) = Assert.Single(FindQuads(Ui.Colors.BorderStrong));
        Assert.True(size.X > TrackWidth);
        StudioUi.EndWindow();
    }

    [Fact]
    public void WhenAKeyIsShown_ThenItsSquareIsBeforeItsLabelAndAnotherFitsOnItsLine()
    {
        StudioUi.BarKey("New"u8, StudioUiBarFill.Bright);
        var first = StudioUi.State.WindowLayout.LastItem.Rectangle;
        StudioUi.SameLine();
        StudioUi.BarKey("Both"u8, StudioUiBarFill.Solid);
        var second = StudioUi.State.WindowLayout.LastItem.Rectangle;

        var square = Assert.Single(FindQuads(Ui.Colors.Text));
        Assert.Equal((new Vector2(22, Top + 3), new Vector2(10)), square);
        Assert.Equal(first.Position.Y, second.Position.Y);
        Assert.True(second.Position.X >= first.Position.X + first.Size.X);
        StudioUi.EndWindow();
    }

    private static StudioUiBarPart CreatePart(float share, StudioUiBarFill fill)
    {
        return new StudioUiBarPart
        {
            Share = share,
            Fill = fill
        };
    }

    private static List<(Vector2 Position, Vector2 Size)> FindQuads(Color color)
    {
        var found = new List<(Vector2, Vector2)>();
        for (var i = 0; i < Ui.State.Shapes.Count; i++)
        {
            ref readonly var quad = ref Ui.State.Shapes.Items[i];
            if (quad.Color == color && quad.Kind == ShapeKind.Rectangle)
            {
                found.Add((quad.TopLeft, quad.BottomRight - quad.TopLeft));
            }
        }

        return found;
    }
}
