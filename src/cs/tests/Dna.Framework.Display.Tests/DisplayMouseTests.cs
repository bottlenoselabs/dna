// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class DisplayMouseTests
{
    [Theory]
    [InlineData(640, 360, 640, 360)]
    [InlineData(-50, 360, 12, 360)]
    [InlineData(640, -50, 640, 12)]
    [InlineData(1280, 360, 1268, 360)]
    [InlineData(5000, 5000, 1268, 708)]
    public void WhenThePointerIsKeptInside_ThenItStopsJustBeforeTheEdge(
        float x,
        float y,
        float keptX,
        float keptY)
    {
        var kept = Display.KeepInside(
            new Vector2(x, y),
            new Vector2(1280, 720),
            default);

        Assert.Equal(new Vector2(keptX, keptY), kept);
    }

    [Fact]
    public void GivenAWindowSmallerThanItsEdges_WhenThePointerIsKeptInside_ThenItIsInTheMiddle()
    {
        var kept = Display.KeepInside(
            new Vector2(100, 100),
            new Vector2(6, 2),
            default);

        Assert.Equal(new Vector2(3, 1), kept);
    }

    [Theory]
    [InlineData(200, 100, 200, 100)]
    [InlineData(0, 0, 100, 50)]
    [InlineData(5000, 5000, 1268, 450)]
    public void GivenAnAreaOfTheWindow_WhenThePointerIsKeptInside_ThenItStaysInTheArea(
        float x,
        float y,
        float keptX,
        float keptY)
    {
        var area = new DisplayArea
        {
            Position = new Vector2(100, 50),
            Size = new Vector2(1180, 400)
        };

        var kept = Display.KeepInside(
            new Vector2(x, y),
            new Vector2(1280, 720),
            area);

        Assert.Equal(new Vector2(keptX, keptY), kept);
    }

    [Fact]
    public void GivenAnAreaAtTheWindowsEdge_WhenThePointerIsKeptInside_ThenItStaysOffTheEdge()
    {
        var window = new Vector2(1280, 720);
        var area = new DisplayArea { Size = window };

        var kept = Display.KeepInside(
            Vector2.Zero,
            window,
            area);

        Assert.Equal(new Vector2(12, 12), kept);
    }

    [Theory]
    [InlineData(1, 400, 400)]
    [InlineData(2, 400, 401)]
    [InlineData(3, 401, 403)]
    [InlineData(4, 403, 406)]
    public void GivenAPointerThatDnaMoved_WhenTheMouseMovesByOne_ThenDnasMoveIsNotCounted(
        float pointerMovement,
        float lastPointer,
        float pointer)
    {
        var movement = Display.GetMouseMovement(
            new Vector2(pointerMovement, 0),
            new Vector2(lastPointer, 0),
            new Vector2(pointer, 0));

        Assert.Equal(new Vector2(1, 0), movement);
    }
}
