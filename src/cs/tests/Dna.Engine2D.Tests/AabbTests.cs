// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Tests;

public sealed class AabbTests
{
    private static readonly Vector2 HalfSize = new(4, 6);

    private readonly Aabb _box = new()
    {
        Minimum = new Vector2(10, 20),
        Maximum = new Vector2(30, 60)
    };

    [Fact]
    public void WhenABoxIsCreated_ThenItGoesHalfItsSizeEachWayFromItsCenter()
    {
        var box = Aabb.Create(new Vector2(100, 50), new Vector2(14, 24));

        Assert.Equal(new Vector2(86, 26), box.Minimum);
        Assert.Equal(new Vector2(114, 74), box.Maximum);
    }

    [Theory]
    [InlineData(25, 50, 40, 70)]
    [InlineData(0, 0, 100, 100)]
    [InlineData(15, 30, 20, 40)]
    [InlineData(29, 59, 31, 61)]
    [InlineData(10, 20, 30, 60)]
    public void WhenABoxSharesSomeOfAnother_ThenTheyOverlap(
        float left,
        float bottom,
        float right,
        float top)
    {
        var other = new Aabb
        {
            Minimum = new Vector2(left, bottom),
            Maximum = new Vector2(right, top)
        };

        Assert.True(_box.Overlaps(other));
        Assert.True(other.Overlaps(_box));
    }

    [Theory]
    [InlineData(31, 20, 40, 60)]
    [InlineData(10, 0, 30, 19)]
    [InlineData(30, 20, 40, 60)]
    [InlineData(-5, 20, 10, 60)]
    [InlineData(10, 60, 30, 70)]
    [InlineData(10, 0, 30, 20)]
    [InlineData(30, 60, 40, 70)]
    public void WhenABoxIsApartFromAnotherOrOnlyTouchesIt_ThenTheyDoNotOverlap(
        float left,
        float bottom,
        float right,
        float top)
    {
        var other = new Aabb
        {
            Minimum = new Vector2(left, bottom),
            Maximum = new Vector2(right, top)
        };

        Assert.False(_box.Overlaps(other));
        Assert.False(other.Overlaps(_box));
    }

    [Theory]
    [InlineData(0, 40, 20, 0, 10, 40, -1, 0)]
    [InlineData(40, 40, -20, 0, 30, 40, 1, 0)]
    [InlineData(20, 0, 0, 40, 20, 20, 0, -1)]
    [InlineData(20, 100, 0, -80, 20, 60, 0, 1)]
    [InlineData(0, 30, 20, 20, 10, 40, -1, 0)]
    [InlineData(15, 10, 10, 20, 20, 20, 0, -1)]
    public void WhenASegmentGoesIntoABox_ThenItHitsTheSideThatItReachesFirst(
        float startX,
        float startY,
        float displacementX,
        float displacementY,
        float hitX,
        float hitY,
        float normalX,
        float normalY)
    {
        var isHit = _box.TryHitSegment(new Vector2(startX, startY), new Vector2(displacementX, displacementY), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(hitX, hitY), hit.Position);
        Assert.Equal(new Vector2(normalX, normalY), hit.Normal);
    }

    [Theory]
    [InlineData(0, 40, 9, 0)]
    [InlineData(0, 70, 40, 0)]
    [InlineData(0, 40, -20, 0)]
    [InlineData(0, 70, 40, -9)]
    [InlineData(0, 40, 0, 0)]
    public void WhenASegmentStopsShortOfABoxOrGoesBesideIt_ThenItMisses(
        float startX,
        float startY,
        float displacementX,
        float displacementY)
    {
        var isHit = _box.TryHitSegment(new Vector2(startX, startY), new Vector2(displacementX, displacementY), out _);

        Assert.False(isHit);
    }

    [Fact]
    public void WhenASegmentEndsOnASideOfABox_ThenItHitsIt()
    {
        var isHit = _box.TryHitSegment(new Vector2(0, 40), new Vector2(10, 0), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(10, 40), hit.Position);
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(0, 0)]
    [InlineData(-3, 2)]
    public void WhenASegmentStartsInsideABox_ThenItHitsWhereItStartsWithoutANormal(float displacementX, float displacementY)
    {
        var start = new Vector2(20, 40);

        var isHit = _box.TryHitSegment(start, new Vector2(displacementX, displacementY), out var hit);

        Assert.True(isHit);
        Assert.Equal(start, hit.Position);
        Assert.Equal(Vector2.Zero, hit.Normal);
    }

    [Theory]
    [InlineData(5, 0, true)]
    [InlineData(5, 30, true)]
    [InlineData(-5, 0, false)]
    [InlineData(0, 5, false)]
    [InlineData(-5, 5, false)]
    public void WhenASegmentStartsOnASideOfABox_ThenItHitsOnlyIfItGoesIn(
        float displacementX,
        float displacementY,
        bool goesIn)
    {
        var start = new Vector2(10, 40);

        var isHit = _box.TryHitSegment(start, new Vector2(displacementX, displacementY), out var hit);

        Assert.Equal(goesIn, isHit);
        if (goesIn)
        {
            Assert.Equal(start, hit.Position);
            Assert.Equal(-Vector2.UnitX, hit.Normal);
        }
    }

    [Fact]
    public void WhenASegmentGoesThroughACornerOfABox_ThenItHitsTheBottomOrTop()
    {
        var isHit = _box.TryHitSegment(new Vector2(0, 10), new Vector2(20, 20), out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(10, 20), hit.Position);
        Assert.Equal(-Vector2.UnitY, hit.Normal);
    }

    [Theory]
    [InlineData(0, 40, 20, 0, 6, 40, -1, 0)]
    [InlineData(50, 40, -30, 0, 34, 40, 1, 0)]
    [InlineData(20, 100, 0, -50, 20, 66, 0, 1)]
    [InlineData(20, 0, 0, 30, 20, 14, 0, -1)]
    [InlineData(33, 100, 0, -50, 33, 66, 0, 1)]
    [InlineData(0, 76, 20, -20, 10, 66, 0, 1)]
    public void WhenABoxMovesIntoAnother_ThenItStopsWhereItsSideTouches(
        float centerX,
        float centerY,
        float displacementX,
        float displacementY,
        float hitX,
        float hitY,
        float normalX,
        float normalY)
    {
        var isHit = _box.TryHitBox(
            new Vector2(centerX, centerY),
            HalfSize,
            new Vector2(displacementX, displacementY),
            out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(hitX, hitY), hit.Position);
        Assert.Equal(new Vector2(normalX, normalY), hit.Normal);
    }

    [Theory]
    [InlineData(34, 100, 0, -100)]
    [InlineData(0, 40, 5.9f, 0)]
    [InlineData(0, 40, -20, 0)]
    [InlineData(0, 100, 50, -20)]
    public void WhenABoxStopsShortOfAnotherOrGoesBesideIt_ThenItMisses(
        float centerX,
        float centerY,
        float displacementX,
        float displacementY)
    {
        var isHit = _box.TryHitBox(
            new Vector2(centerX, centerY),
            HalfSize,
            new Vector2(displacementX, displacementY),
            out _);

        Assert.False(isHit);
    }

    [Theory]
    [InlineData(0, -1, true)]
    [InlineData(5, -1, true)]
    [InlineData(5, 0, false)]
    [InlineData(-5, 0, false)]
    [InlineData(0, 3, false)]
    [InlineData(5, 3, false)]
    public void GivenABoxThatStandsOnAnother_WhenItMoves_ThenItHitsOnlyIfItPushesDown(
        float displacementX,
        float displacementY,
        bool pushesDown)
    {
        var standing = new Vector2(20, 66);

        var isHit = _box.TryHitBox(
            standing,
            HalfSize,
            new Vector2(displacementX, displacementY),
            out var hit);

        Assert.Equal(pushesDown, isHit);
        if (pushesDown)
        {
            Assert.Equal(standing, hit.Position);
            Assert.Equal(Vector2.UnitY, hit.Normal);
        }
    }

    [Theory]
    [InlineData(100, 0)]
    [InlineData(0, -100)]
    [InlineData(0, 0)]
    public void GivenABoxInsideAnother_WhenItMoves_ThenItIsNotStoppedSoItCanGetOut(float displacementX, float displacementY)
    {
        var isHit = _box.TryHitBox(
            new Vector2(20, 40),
            HalfSize,
            new Vector2(displacementX, displacementY),
            out _);

        Assert.False(isHit);
    }

    [Fact]
    public void WhenTheCornersOfTwoBoxesMeet_ThenTheMovingOneIsStoppedByTheBottomOrTop()
    {
        var isHit = _box.TryHitBox(
            new Vector2(0, 80),
            HalfSize,
            new Vector2(12, -28),
            out var hit);

        Assert.True(isHit);
        Assert.Equal(new Vector2(6, 66), hit.Position);
        Assert.Equal(Vector2.UnitY, hit.Normal);
    }
}
