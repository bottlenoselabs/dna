// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int ClippedKindCount = 10;

    private static readonly ShapeCorners UnevenCorners = new()
    {
        TopLeft = 2,
        TopRight = 14,
        BottomLeft = 0,
        BottomRight = 8
    };

    private static readonly Matrix4x4 PixelsToUnits = Matrix4x4.CreateTranslation(-Middle.X, -Middle.Y, 0) * Matrix4x4.CreateScale(1.8f / Size);

    public static TheoryData<int, bool> GetClippedKinds()
    {
        var data = new TheoryData<int, bool>();
        for (var kind = 0; kind < ClippedKindCount; kind++)
        {
            data.Add(kind, false);
            data.Add(kind, true);
        }

        return data;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(0.5f, false)]
    [InlineData(0.5f, true)]
    public void WhenAShapeIsClipped_ThenItLooksLikeTheClip(float rotation, bool hasPerspective)
    {
        InitializeOrSkip(default);
        var planeToWorld = hasPerspective ? PixelsToUnits * TurnedAndLeaning : Matrix4x4.Identity;
        var worldToClip = hasPerspective ? CreatePerspective() : PixelsToClip;
        var size = new Vector2(44, 30);
        _shapes.AddRectangle(_shapes.AddPlane(planeToWorld), Middle, size, UnevenCorners, Filled with { Rotation = rotation });
        var expected = DrawAndRead(worldToClip);
        var clipOptions = new ShapeClipOptions
        {
            CornerRadii = UnevenCorners,
            Rotation = rotation
        };
        var plane = _shapes.AddPlane(planeToWorld);
        var clip = _shapes.AddClip(plane, Middle, size, clipOptions);
        _shapes.AddRectangle(plane, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead(worldToClip);

        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 2);
    }

    [Fact]
    public void WhenAClipIsASquareWithRoundCorners_ThenItIsACircle()
    {
        InitializeOrSkip(default);
        _shapes.AddCircle(default, Middle, 20, Filled);
        var expected = DrawAndRead();
        var clip = _shapes.AddClip(default, Middle, new Vector2(40), new ShapeClipOptions { CornerRadii = new ShapeCorners(100) });
        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Fact]
    public void WhenAClipIsLongWithRoundCorners_ThenItsEndsAreHalfCircles()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle, new Vector2(40, 20), 10, Filled);
        var expected = DrawAndRead();
        var clip = _shapes.AddClip(default, Middle, new Vector2(40, 20), new ShapeClipOptions { CornerRadii = new ShapeCorners(100) });
        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Theory]
    [MemberData(nameof(GetClippedKinds))]
    public void GivenAClipLargerThanTheImage_WhenAShapeOfAnyKindIsClipped_ThenItLooksTheSame(int kind, bool hasPerspective)
    {
        InitializeOrSkip(default);
        var planeToWorld = hasPerspective ? PixelsToUnits * TurnedAndLeaning : Matrix4x4.Identity;
        var worldToClip = hasPerspective ? CreatePerspective() : PixelsToClip;
        AddClippedKind(kind, _shapes.AddPlane(planeToWorld), default);
        var expected = DrawAndRead(worldToClip);
        var plane = _shapes.AddPlane(planeToWorld);
        AddClippedKind(kind, plane, _shapes.AddClip(plane, Middle, new Vector2(3 * Size), default));

        var pixels = DrawAndRead(worldToClip);

        var differentCount = pixels.Zip(expected, static (pixel, other) => pixel != other).Count(static isDifferent => isDifferent);
        Assert.InRange(differentCount, 0, 20);
    }

    [Theory]
    [MemberData(nameof(GetClippedKinds))]
    public void WhenAShapeOfAnyKindIsClipped_ThenOnlyWhatIsInsideIsDrawn(int kind, bool hasPerspective)
    {
        InitializeOrSkip(default);
        var planeToWorld = hasPerspective ? PixelsToUnits * TurnedAndLeaning : Matrix4x4.Identity;
        var clipToWorld = hasPerspective ? PixelsToUnits * Matrix4x4.CreateRotationY(0.7f) * Matrix4x4.CreateTranslation(0.1f, 0, 0.3f) : Matrix4x4.Identity;
        var worldToClip = hasPerspective ? CreatePerspective() : PixelsToClip;
        var clipSize = new Vector2(34, 26);
        _shapes.AddRectangle(_shapes.AddPlane(clipToWorld), Middle, clipSize, 9, Filled with { Rotation = 0.4f });
        var clipPixels = DrawAndRead(worldToClip);
        AddClippedKind(kind, _shapes.AddPlane(planeToWorld), default);
        var whole = DrawAndRead(worldToClip);
        var clipOptions = new ShapeClipOptions
        {
            CornerRadii = new ShapeCorners(9),
            Rotation = 0.4f
        };
        var clip = _shapes.AddClip(_shapes.AddPlane(clipToWorld), Middle, clipSize, clipOptions);
        AddClippedKind(kind, _shapes.AddPlane(planeToWorld), clip);

        var pixels = DrawAndRead(worldToClip);

        Assert.InRange(GetDrawnArea(pixels), 15, GetDrawnArea(whole) * 0.98f);
        ForEachPixel((x, y) =>
        {
            var expected = Vector3.Lerp(new Vector3(255), GetChannels(GetPixel(whole, x, y)), GetCoverage(GetPixel(clipPixels, x, y)));
            var difference = Vector3.Abs(GetChannels(GetPixel(pixels, x, y)) - expected);
            Assert.InRange(GetLargestChannel(difference), 0, 4);
        });
    }

    [Fact]
    public void GivenAClipInsideTwoOthers_WhenAShapeIsClipped_ThenItIsDrawnWhereAllOverlap()
    {
        InitializeOrSkip(default);
        Vector2[] centers = [new(28, 32), new(38, 30), new(32, 40)];
        float[] radii = [20, 8, 0];
        var expected = Enumerable.Repeat(1f, Size * Size).ToArray();
        for (var index = 0; index < centers.Length; index++)
        {
            _shapes.AddRectangle(default, centers[index], new Vector2(40), radii[index], Filled with { Rotation = index });
            expected = [.. DrawAndRead().Zip(expected, static (pixel, coverage) => Math.Min(GetCoverage(pixel), coverage))];
        }

        var clip = default(ShapeClip);
        for (var index = 0; index < centers.Length; index++)
        {
            var clipOptions = new ShapeClipOptions
            {
                CornerRadii = new ShapeCorners(radii[index]),
                Rotation = index,
                Inside = clip
            };
            clip = _shapes.AddClip(default, centers[index], new Vector2(40), clipOptions);
        }

        _shapes.AddRectangle(default, Middle, new Vector2(200), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 300, 1300);
        for (var index = 0; index < pixels.Length; index++)
        {
            Assert.InRange(GetCoverage(pixels[index]) - expected[index], -0.01f, 0.01f);
        }
    }

    [Fact]
    public void GivenShapesWithDifferentClips_WhenTheyAreDrawn_ThenEachHasItsOwn()
    {
        InitializeOrSkip(default);
        var left = _shapes.AddClip(default, new Vector2(16, 32), new Vector2(20), default);
        var right = _shapes.AddClip(default, new Vector2(48, 32), new Vector2(20), default);
        var commands = _commandPool.Begin();
        _shapes.AddRectangle(default, Middle, new Vector2(Size, 10), 0, Filled with { Clip = left });
        _shapes.AddRectangle(default, Middle, new Vector2(Size, 10), 0, Filled with { Clip = right });
        _shapes.AddRectangle(default, new Vector2(32, 60), new Vector2(Size, 4), 0, Filled);
        var drawer = CreateFrameDrawer(commands, PixelsToClip);

        BeginRenderPass(commands);
        drawer.Draw(commands);
        Submit(commands);

        var pixels = ReadPixels();
        Assert.Equal(2, drawer.Draws.Count);
        Assert.Equal(Black, GetPixel(pixels, 16, 32));
        Assert.Equal(White, GetPixel(pixels, 32, 32));
        Assert.Equal(Black, GetPixel(pixels, 48, 32));
        Assert.Equal(Black, GetPixel(pixels, 32, 60));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(-20, 20)]
    [InlineData(20, -20)]
    public void GivenAClipWithoutASize_WhenAShapeIsClipped_ThenNothingIsDrawn(float width, float height)
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(width, height), default);
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAClipNarrowerThanAPixel_WhenAShapeIsClipped_ThenItIsAsFaint()
    {
        InitializeOrSkip(default);
        _shapes.AddRectangle(default, Middle + new Vector2(0.5f, 0), new Vector2(0.4f, 30), 0, Filled);
        var expected = DrawAndRead();
        var clip = _shapes.AddClip(default, Middle + new Vector2(0.5f, 0), new Vector2(0.4f, 30), default);
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.InRange(GetDrawnArea(pixels), 10, 14);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 1);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 0.0000001f)]
    public void GivenAClipSeenFromItsSide_WhenAShapeIsClipped_ThenNothingIsDrawn(float sine, float cosine)
    {
        InitializeOrSkip(default);
        var turnedToItsSide = Matrix4x4.Identity;
        turnedToItsSide.M11 = cosine;
        turnedToItsSide.M13 = -sine;
        turnedToItsSide.M31 = sine;
        turnedToItsSide.M33 = cosine;
        var side = _shapes.AddPlane(turnedToItsSide);
        var clip = _shapes.AddClip(side, Vector2.Zero, new Vector2(1), default);
        _shapes.AddRectangle(default, Vector2.Zero, new Vector2(1), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAClipBehindTheCamera_WhenAShapeIsClipped_ThenNothingIsDrawn()
    {
        InitializeOrSkip(default);
        var behind = _shapes.AddPlane(Matrix4x4.CreateTranslation(0, 0, 4));
        var clip = _shapes.AddClip(behind, Vector2.Zero, new Vector2(2), default);
        _shapes.AddRectangle(default, Vector2.Zero, new Vector2(1), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.All(pixels, static pixel => Assert.Equal(White, pixel));
    }

    [Fact]
    public void GivenAsManyClipsAsThereCanBe_WhenAShapeHasTheLast_ThenItIsClipped()
    {
        const int MaximumClipCount = 16_383;
        InitializeOrSkip(new ShapeBatchOptions { MaximumClipCount = MaximumClipCount });
        var clip = default(ShapeClip);
        for (var index = 0; index < MaximumClipCount; index++)
        {
            clip = _shapes.AddClip(default, new Vector2(16, 32), new Vector2(index == MaximumClipCount - 1 ? 20 : 0), default);
        }

        _shapes.AddRectangle(default, Middle, new Vector2(Size), 0, Filled with { Clip = clip });

        var pixels = DrawAndRead();

        Assert.Equal(400, GetDrawnArea(pixels));
        Assert.Empty(LogMessages.Messages);
    }

    [Fact]
    public void GivenABatchFullOfClips_WhenMoreAreAdded_ThenTheirShapesAreLeftOutWithAWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumClipCount = 1 });
        var first = _shapes.AddClip(default, Middle, new Vector2(20), default);
        var second = _shapes.AddClip(default, Middle, new Vector2(20), default);
        var inside = _shapes.AddClip(default, Middle, new Vector2(20), new ShapeClipOptions { Inside = second });

        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = first });
        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = second });
        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = inside });

        Assert.Equal(1, _shapes.Count);
        Assert.Contains("1 clips", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public void GivenAPlaneThatDidNotFit_WhenAClipIsOnIt_ThenItsShapesAreLeftOutWithOneWarning()
    {
        InitializeOrSkip(new ShapeBatchOptions { MaximumPlaneCount = 1 });
        _ = _shapes.AddPlane(Matrix4x4.Identity);
        var plane = _shapes.AddPlane(Matrix4x4.Identity);
        var clip = _shapes.AddClip(plane, Middle, new Vector2(20), default);

        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = clip });

        AssertLeftOut("1 planes");
    }

    [Fact]
    public void GivenAPlaneFromTheFrameBefore_WhenAClipIsOnIt_ThenACheckFailsAndItsShapesAreLeftOut()
    {
        InitializeOrSkip(default);
        var plane = _shapes.AddPlane(Matrix4x4.Identity);
        _ = DrawAndRead();
        var clip = _shapes.AddClip(plane, Middle, new Vector2(20), default);

        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = clip });

        AssertLeftOut("add the planes again");
    }

    [Fact]
    public void GivenAClipFromTheFrameBefore_WhenAShapeHasIt_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(20), default);
        _ = DrawAndRead();

        _shapes.AddCircle(default, Middle, 10, Filled with { Clip = clip });

        AssertLeftOut("add the clips again");
    }

    [Fact]
    public void GivenAClipFromTheFrameBefore_WhenAClipIsInsideIt_ThenACheckFails()
    {
        InitializeOrSkip(default);
        var clip = _shapes.AddClip(default, Middle, new Vector2(20), default);
        _ = DrawAndRead();

        _ = _shapes.AddClip(default, Middle, new Vector2(20), new ShapeClipOptions { Inside = clip });

        AssertLeftOut("add the clips again");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(16_384)]
    public void WhenABatchIsMadeWithAClipCountOutOfRange_ThenItIsAnError(int maximumClipCount)
    {
        var result = ShapeBatch.Create(new ShapeBatchOptions { MaximumClipCount = maximumClipCount });

        Assert.True(result.IsError);
        Assert.Equal(ErrorCode.OutOfRange, result.Error.Code);
    }

    private void AddClippedKind(
        int kind,
        ShapePlane plane,
        ShapeClip clip)
    {
        var options = new ShapeOptions
        {
            Color = new Color(20, 60, 230, 200),
            BorderColor = new Color(60, 20, 30),
            BorderWidth = 4,
            WidthUnit = ShapeWidthUnit.Plane,
            Clip = clip
        };
        var gradientOptions = new ShapeGradientOptions
        {
            End = new Vector2(Size, Size),
            StartColor = BlueColor,
            EndColor = YellowColor
        };
        AddKind(kind, plane, options, gradientOptions);
    }

    private void AddKind(
        int kind,
        ShapePlane plane,
        in ShapeOptions options,
        in ShapeGradientOptions gradientOptions)
    {
        switch (kind)
        {
            case 0:
                _shapes.AddRectangle(plane, Middle, new Vector2(50, 40), 8, options);
                break;
            case 1:
                var ring = options with { Color = default };
                _shapes.AddCircle(plane, Middle, 18, ring);
                break;
            case 2:
                _shapes.AddStar(plane, Middle, 30, 15, 5, 2, options);
                break;
            case 3:
                _shapes.AddEllipse(plane, Middle, new Vector2(30, 24), options with { Gradient = _shapes.AddGradient(gradientOptions) });
                break;
            case 4:
                _shapes.AddRectangle(plane, Middle, new Vector2(30, 24), 5, options with { Dash = CreateDashed(6, 4, ShapeCap.Flat).Dash });
                break;
            case 5:
                _shapes.AddArc(plane, Middle, 16, 0, 6, 8, ShapeCap.Round, options);
                break;
            case 6:
                _shapes.AddRectangle(plane, Middle, new Vector2(40, 30), 5, options with { Blur = 4 });
                break;
            case 7:
                _shapes.AddPath(plane, [First, Second, Third], 14, default, options);
                break;
            case 8:
                _shapes.AddPath(plane, [CreatePathPoint(First, 6), CreatePathPoint(Second, 20), CreatePathPoint(Third, 10)], default, options);
                break;
            default:
                _shapes.AddPath(plane, [First, Second, Third], 14, default, options with { Dash = CreateDashed(9, 5, ShapeCap.Flat).Dash });
                break;
        }
    }
}
