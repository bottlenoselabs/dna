// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed partial class ShapeBatchTests
{
    private const int SharpRectangle = 0;
    private const int RoundRectangle = 1;
    private const int RectangleWithCuts = 2;
    private const int Circle = 3;
    private const int WideEllipse = 4;
    private const int TallEllipse = 5;
    private const int TriangleInOrder = 6;
    private const int TriangleInReverse = 7;
    private const int Hexagon = 8;
    private const int SharpStar = 9;
    private const int RoundStar = 10;
    private const int BluntStar = 11;
    private const int PieWithNotch = 12;
    private const int PieInReverse = 13;
    private const int OutlineCount = 14;
    private const float DashedBorderWidth = 4;
    private const float OutlineRotation = 0.3f;

    public static TheoryData<int, float, float, float> GetFlatDashesOnBorders()
    {
        return new TheoryData<int, float, float, float>
        {
            { SharpRectangle, 20, 20, -0.25f },
            { RoundRectangle, 9, 7, 0.1f },
            { RectangleWithCuts, 20, 16, 0.2f },
            { Circle, 11, 8, 0.2f },
            { WideEllipse, 10, 7, 0 },
            { TallEllipse, 10, 7, 0.4f },
            { TriangleInOrder, 9, 8, 0 },
            { TriangleInReverse, 9, 8, 0 },
            { Hexagon, 12, 12, -0.25f },
            { SharpStar, 19, 18, -0.257f },
            { RoundStar, 15, 16, 0.26f },
            { RoundStar, 8, 9, 0 },
            { RoundStar, 12, 9, 0.501f },
            { BluntStar, 12, 9, 0.2f },
            { PieWithNotch, 17, 23, -0.2f },
            { PieWithNotch, 12, 9, 0.001f },
            { PieInReverse, 10, 15, 0.28f }
        };
    }

    public static TheoryData<int> GetOutlines()
    {
        return [.. Enumerable.Range(0, OutlineCount)];
    }

    [Theory]
    [MemberData(nameof(GetFlatDashesOnBorders))]
    public void WhenABorderIsDashed_ThenEachDashIsAPieceOfTheOutline(
        int outline,
        float length,
        float gapLength,
        float offset)
    {
        InitializeOrSkip(default);
        AddOutlinedShape(outline, CreateDashedBorder(0, 0, 0, ShapeCap.Flat));
        var solid = DrawAndRead();
        var points = GetClosePoints(GetOutline(outline));
        var outlineLength = GetLengthOfPath(points);
        var period = outlineLength / MathF.Round(outlineLength / (length + gapLength));
        var dashShare = length / (length + gapLength);
        AddOutlinedShape(outline, CreateDashedBorder(length, gapLength, offset, ShapeCap.Flat));

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            if (GetPixel(solid, x, y) == Black)
            {
                var pastCut = GetDistancePastCut(points, GetPixelCenter(x, y), period, dashShare, offset);
                Assert.InRange(GetCoverage(GetPixel(pixels, x, y)) - Math.Clamp(0.5f - pastCut, 0, 1), -0.3f, 0.3f);
            }
        });
    }

    [Theory]
    [InlineData(SharpRectangle, 20, 0.5f)]
    [InlineData(RoundRectangle, 13, 0.1f)]
    [InlineData(RectangleWithCuts, 12, 0.25f)]
    [InlineData(Circle, 9, 0.2f)]
    [InlineData(WideEllipse, 12, 0.3f)]
    [InlineData(TallEllipse, 12, 0)]
    [InlineData(TriangleInOrder, 17, 0)]
    [InlineData(TriangleInReverse, 17, 0)]
    [InlineData(Hexagon, 12, 0.5f)]
    [InlineData(SharpStar, 19.5f, 0.5f)]
    [InlineData(RoundStar, 15.5f, 0.5f)]
    [InlineData(BluntStar, 11, 0.5f)]
    [InlineData(PieWithNotch, 15, 0.83f)]
    [InlineData(PieInReverse, 13, 0.5f)]
    public void WhenABorderIsDotted_ThenEachDotIsACircleInTheMiddleOfTheBorder(
        int outline,
        float gapLength,
        float offset)
    {
        InitializeOrSkip(default);
        AddOutlinedShape(outline, Filled with { Rotation = OutlineRotation });
        var solid = DrawAndRead();
        var points = GetOutline(outline);
        var outlineLength = GetLengthOfPath(points);
        var dotCount = MathF.Round(outlineLength / gapLength);
        for (var index = 0; index < dotCount; index++)
        {
            _shapes.AddCircle(default, GetMiddleOfBorder(points, (index + offset) / dotCount * outlineLength, outline is TriangleInReverse or PieInReverse), DashedBorderWidth / 2, Filled);
        }

        var expected = DrawAndRead();
        AddOutlinedShape(outline, CreateDashedBorder(0, gapLength, offset, ShapeCap.Round));

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifferenceInside(pixels, expected, solid), 0, 24);
    }

    [Theory]
    [InlineData(ShapeCap.Flat, 0)]
    [InlineData(ShapeCap.Round, 0)]
    [InlineData(ShapeCap.Flat, 0.9f)]
    [InlineData(ShapeCap.Round, 0.9f)]
    public void GivenPerspective_WhenACirclesBorderIsDashed_ThenEachDashLooksLikeAnArc(ShapeCap cap, float angle)
    {
        InitializeOrSkip(default);
        const float width = 0.2f;
        const float radius = 0.85f;
        var planeToWorld = Matrix4x4.CreateRotationX(angle);
        var plane = _shapes.AddPlane(planeToWorld);
        AddArcs(
            plane,
            radius - (width / 2),
            width,
            cap,
            CreateFill(ShapeWidthUnit.Plane));
        var expected = DrawAndRead(CreatePerspective());
        var options = CreateBorder(BlackColor, width, ShapeWidthUnit.Plane);
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, radius, options with { Dash = CreateSixDashes(radius, cap) });

        var pixels = DrawAndRead(CreatePerspective());

        Assert.InRange(GetDrawnArea(pixels), 50, 2000);
        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(ShapeCap.Flat)]
    [InlineData(ShapeCap.Round)]
    public void GivenAWidthInPixels_WhenACirclesBorderIsDashedOnAScaledPlane_ThenEachDashLooksLikeAnArc(ShapeCap cap)
    {
        InitializeOrSkip(default);
        const float scale = 30;
        const float width = 6;
        const float radius = 0.9f;
        var planeToWorld = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateTranslation(new Vector3(Middle, 0));
        var plane = _shapes.AddPlane(planeToWorld);
        AddArcs(
            plane,
            radius - (width / 2 / scale),
            width,
            cap,
            Filled);
        var expected = DrawAndRead();
        var options = CreateBorder(BlackColor, width, ShapeWidthUnit.Pixels);
        _shapes.AddCircle(_shapes.AddPlane(planeToWorld), Vector2.Zero, radius, options with { Dash = CreateSixDashes(radius, cap) });

        var pixels = DrawAndRead();

        Assert.InRange(GetLargestDifference(pixels, expected), 0, 20);
    }

    [Theory]
    [InlineData(SharpRectangle)]
    [InlineData(Circle)]
    [InlineData(WideEllipse)]
    [InlineData(SharpStar)]
    [InlineData(PieWithNotch)]
    public void GivenALeaningPlane_WhenABorderInPixelsIsDotted_ThenItsDotsAreAsLargeOnTheImage(int outline)
    {
        InitializeOrSkip(default);
        const float width = 5;
        const int dotCount = 5;
        var planeToWorld = Matrix4x4.CreateTranslation(new Vector3(-Middle, 0)) * Matrix4x4.CreateScale(1 / 36f) * Matrix4x4.CreateRotationX(0.8f);
        var dash = new ShapeDash
        {
            GapLength = GetLengthOfPath(GetOutline(outline)) / dotCount,
            Offset = 0.5f
        };
        var options = new ShapeOptions
        {
            BorderColor = BlackColor,
            BorderWidth = width,
            Dash = dash
        };
        AddOutlinedShape(outline, options, _shapes.AddPlane(planeToWorld));

        var pixels = DrawAndRead(CreatePerspective());

        var area = dotCount * MathF.PI * width * width / 4;
        Assert.InRange(GetDrawnArea(pixels), area * 0.94f, area * 1.04f);
    }

    [Fact]
    public void GivenAFill_WhenABorderIsDashed_ThenTheGapsShowTheFill()
    {
        InitializeOrSkip(default);
        var options = new ShapeOptions
        {
            Color = new Color(33, 44, 55, 77),
            BorderColor = new Color(90, 121, 153, 77),
            BorderWidth = 6
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options);
        var bordered = DrawAndRead();
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options with { BorderWidth = 0 });
        var filled = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 20,
            GapLength = 20,
            Offset = -0.25f,
            Cap = ShapeCap.Flat
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var isInGap = x is >= 22 and < 42 || y is >= 22 and < 42;
            Assert.Equal(GetPixel(isInGap ? filled : bordered, x, y), GetPixel(pixels, x, y));
        });
    }

    [Fact]
    public void GivenGradients_WhenABorderIsDashed_ThenItsDashesAndGapsKeepThem()
    {
        InitializeOrSkip(default);
        var fill = new ShapeGradientOptions
        {
            Start = new Vector2(-20, 0),
            End = new Vector2(20, 0),
            StartColor = BlackColor,
            EndColor = WhiteColor
        };
        var border = fill with
        {
            StartColor = new Color(255, 0, 0),
            EndColor = new Color(0, 0, 255)
        };
        var gradient = _shapes.AddGradient(fill);
        var borderGradient = _shapes.AddGradient(border);
        var options = new ShapeOptions
        {
            Gradient = gradient,
            BorderGradient = borderGradient,
            BorderWidth = 6
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options);
        var bordered = DrawAndRead();
        gradient = _shapes.AddGradient(fill);
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, new ShapeOptions { Gradient = gradient });
        var filled = DrawAndRead();
        gradient = _shapes.AddGradient(fill);
        borderGradient = _shapes.AddGradient(border);
        var dash = new ShapeDash
        {
            Length = 20,
            GapLength = 20,
            Offset = -0.25f,
            Cap = ShapeCap.Flat
        };
        options = new ShapeOptions
        {
            Gradient = gradient,
            BorderGradient = borderGradient,
            BorderWidth = 6,
            Dash = dash
        };
        _shapes.AddRectangle(default, Middle, new Vector2(40), 0, options);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) =>
        {
            var isInGap = x is >= 22 and < 42 || y is >= 22 and < 42;
            Assert.Equal(GetPixel(isInGap ? filled : bordered, x, y), GetPixel(pixels, x, y));
        });
    }

    [Theory]
    [MemberData(nameof(GetOutlines))]
    public void GivenNoBorder_WhenAShapeIsDashed_ThenNothingChanges(int outline)
    {
        InitializeOrSkip(default);
        AddOutlinedShape(outline, Filled);
        var expected = DrawAndRead();
        AddOutlinedShape(outline, CreateDashed(5, 5, ShapeCap.Flat));

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [MemberData(nameof(GetOutlines))]
    public void GivenDashesSmallerThanAPixel_WhenABorderIsDrawn_ThenItIsAsFaintAsItsGapsAreWide(int outline)
    {
        InitializeOrSkip(default);
        var border = CreateBorder(BlackColor, DashedBorderWidth, ShapeWidthUnit.Plane);
        AddOutlinedShape(outline, border);
        var solid = DrawAndRead();
        var dash = new ShapeDash
        {
            Length = 0.1f,
            GapLength = 0.3f,
            Cap = ShapeCap.Flat
        };
        AddOutlinedShape(outline, border with { Dash = dash });

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(GetCoverage(GetPixel(pixels, x, y)) - (GetCoverage(GetPixel(solid, x, y)) / 4), -0.01f, 0.01f));
    }

    [Theory]
    [MemberData(nameof(GetOutlines))]
    public void WhenABordersDashesAreMovedAWholePeriod_ThenTheyLookTheSame(int outline)
    {
        InitializeOrSkip(default);
        AddOutlinedShape(outline, CreateDashedBorder(6, 9, 0.25f, ShapeCap.Round));
        var expected = DrawAndRead();
        AddOutlinedShape(outline, CreateDashedBorder(6, 9, -1.75f, ShapeCap.Round));

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GivenAShapeInReverseIsACircle_WhenItsBorderIsDashed_ThenItsDashesRunInReverse(bool isPie)
    {
        InitializeOrSkip(default);
        var border = CreateBorder(BlackColor, 6, ShapeWidthUnit.Plane);
        var options = border with { Dash = CreateSixDashes(14, ShapeCap.Flat) };
        _shapes.AddCircle(default, Middle, 14, options);
        var expected = DrawAndRead();
        if (isPie)
        {
            _shapes.AddPie(default, Middle, 14, MathF.Tau, 0, options);
        }
        else
        {
            var right = Middle + new Vector2(28, 0);
            var side = new Vector2(-14, 14 * MathF.Sqrt(3));
            _shapes.AddTriangle(
                default,
                right,
                Middle + new Vector2(side.X, -side.Y),
                Middle + side,
                28,
                options);
        }

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(
            MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(expected, x, 63 - y))),
            0,
            0.02f));
    }

    [Fact]
    public void GivenExactDashes_WhenABorderIsDrawn_ThenTheyStillFit()
    {
        InitializeOrSkip(default);
        var dash = new ShapeDash
        {
            Length = 11,
            GapLength = 8,
            Cap = ShapeCap.Flat
        };
        var border = CreateBorder(BlackColor, 6, ShapeWidthUnit.Plane);
        _shapes.AddCircle(default, Middle, 22, border with { Dash = dash });
        var expected = DrawAndRead();
        _shapes.AddCircle(default, Middle, 22, border with { Dash = dash with { Fit = ShapeDashFit.Exact } });

        var pixels = DrawAndRead();

        Assert.Equal(expected, pixels);
    }

    [Theory]
    [InlineData(SharpStar, 0)]
    [InlineData(BluntStar, 12)]
    public void GivenDotsOnItsNotches_WhenAStarIsDrawn_ThenItLooksTheSameInAMirror(int outline, float cornerRadius)
    {
        InitializeOrSkip(default);
        var options = CreateBorder(BlackColor, 10, ShapeWidthUnit.Plane) with { Dash = new ShapeDash { GapLength = GetLengthOfPath(GetOutline(outline)) / 10 } };
        _shapes.AddStar(
            default,
            Middle,
            30,
            16,
            5,
            cornerRadius,
            options);

        var pixels = DrawAndRead();

        ForEachPixel((x, y) => Assert.InRange(
            MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(pixels, 63 - x, y))),
            0,
            0.02f));
        Assert.InRange(GetDrawnArea(pixels), 8 * MathF.PI * 25, 10.1f * MathF.PI * 25);
    }

    [Fact]
    public void WhenAShapeIsAddedWithSquareDashes_ThenACheckFailsAndItIsLeftOut()
    {
        InitializeOrSkip(default);

        _shapes.AddRectangle(default, Middle, new Vector2(20), 0, CreateDashed(4, 4, ShapeCap.Square));

        Assert.Equal(0, _shapes.Count);
        Assert.Contains("round or flat ends", Assert.Single(LogMessages.Messages), StringComparison.Ordinal);
    }

    private static ShapeDash CreateSixDashes(float radius, ShapeCap cap)
    {
        return new ShapeDash
        {
            Length = radius * 0.4f,
            GapLength = radius * ((MathF.Tau / 6) - 0.4f),
            Offset = 0.2f,
            Cap = cap
        };
    }

    private static ShapeOptions CreateDashedBorder(
        float length,
        float gapLength,
        float offset,
        ShapeCap cap)
    {
        var dash = new ShapeDash
        {
            Length = length,
            GapLength = gapLength,
            Offset = offset,
            Cap = cap
        };
        return new ShapeOptions
        {
            BorderColor = BlackColor,
            BorderWidth = DashedBorderWidth,
            WidthUnit = ShapeWidthUnit.Plane,
            Rotation = OutlineRotation,
            Dash = dash
        };
    }

    private static float GetLargestDifferenceInside(
        uint[] pixels,
        uint[] expected,
        uint[] solid)
    {
        var largest = 0f;
        ForEachPixel((x, y) =>
        {
            var difference = MathF.Abs(GetCoverage(GetPixel(pixels, x, y)) - GetCoverage(GetPixel(expected, x, y))) * 255;
            largest = GetPixel(solid, x, y) == Black ? Math.Max(largest, difference) : largest;
        });
        return largest;
    }

    private static Vector2 GetMiddleOfBorder(
        ReadOnlySpan<ShapePathPoint> points,
        float along,
        bool isReversed,
        float borderWidth = DashedBorderWidth)
    {
        for (var index = 1; index < points.Length; index++)
        {
            var start = points[index - 1].Position;
            var end = points[index].Position;
            var length = Vector2.Distance(start, end);
            if (length > 0 && along <= length)
            {
                var direction = (end - start) / length;
                var inward = new Vector2(-direction.Y, direction.X) * (isReversed ? -1 : 1);
                return start + (direction * along) + (inward * borderWidth / 2);
            }

            along -= length;
        }

        return points[0].Position;
    }

    private static ShapePathPoint[] GetClosePoints(ReadOnlySpan<ShapePathPoint> points)
    {
        const float mostLengthBetween = 0.1f;
        var closePoints = new List<ShapePathPoint>();
        for (var index = 1; index < points.Length; index++)
        {
            var start = points[index - 1];
            var end = points[index];
            var count = (int)MathF.Ceiling(Vector2.Distance(start.Position, end.Position) / mostLengthBetween);
            closePoints.AddRange(Enumerable.Range(0, count).Select(step => GetPointBetween(start, end, (float)step / count)));
        }

        return [.. closePoints, points[^1]];
    }

    private static float GetDistancePastCut(
        ReadOnlySpan<ShapePathPoint> points,
        Vector2 position,
        float period,
        float dashShare,
        float offset)
    {
        var along = 0f;
        var toDash = float.MaxValue;
        var toGap = float.MaxValue;
        for (var index = 1; index < points.Length; index++)
        {
            along += Vector2.Distance(points[index - 1].Position, points[index].Position);
            var periods = (along / period) - offset;
            var toPoint = Vector2.DistanceSquared(points[index].Position, position);
            if (periods - MathF.Floor(periods) <= dashShare)
            {
                toDash = Math.Min(toDash, toPoint);
            }
            else
            {
                toGap = Math.Min(toGap, toPoint);
            }
        }

        return MathF.Sqrt(MathF.Abs(toDash - toGap)) * (toDash < toGap ? -1 : 1);
    }

    private static ShapePathPoint[] GetOutline(int outline)
    {
        var positions = new List<Vector2>();
        switch (outline)
        {
            case SharpRectangle:
                positions.AddRange([new(12, 12), new(52, 12), new(52, 52), new(12, 52)]);
                break;
            case RoundRectangle:
                AddCurve(positions, new Vector2(18, 20), new Vector2(8), 225, 270);
                AddCurve(positions, new Vector2(48, 18), new Vector2(6), 270, 360);
                AddCurve(positions, new Vector2(42, 40), new Vector2(12), 0, 90);
                AddCurve(positions, new Vector2(15, 47), new Vector2(5), 90, 180);
                AddCurve(positions, new Vector2(18, 20), new Vector2(8), 180, 225);
                break;
            case RectangleWithCuts:
                positions.AddRange([new(10, 16), new(14, 12), new(46, 12), new(54, 20), new(54, 40), new(42, 52), new(26, 52), new(10, 36)]);
                break;
            case Circle:
                AddCurve(positions, Middle, new Vector2(22), 0, 360);
                break;
            case WideEllipse:
                AddCurve(positions, Middle, new Vector2(28, 14), 0, 360);
                break;
            case TallEllipse:
                AddCurve(positions, Middle, new Vector2(14, 28), 0, 360);
                break;
            case TriangleInOrder:
            case TriangleInReverse:
                AddRoundCorners(positions, [First, Second, Third], 6);
                break;
            case Hexagon:
                AddPointsOfStar(
                    positions,
                    24,
                    24,
                    3,
                    0);
                break;
            case SharpStar:
                AddPointsOfStar(
                    positions,
                    30,
                    16,
                    5,
                    0);
                break;
            case RoundStar:
                AddPointsOfStar(
                    positions,
                    30,
                    16,
                    5,
                    5);
                break;
            case BluntStar:
                AddArcsOfBluntStar(positions);
                break;
            case PieWithNotch:
                positions.Add(Middle);
                AddCurve(positions, Middle, new Vector2(24), 20, 290);
                break;
            default:
                positions.Add(Middle);
                AddCurve(positions, Middle, new Vector2(28), 20, 110);
                break;
        }

        var center = outline is TriangleInOrder or TriangleInReverse ? (First + Second + Third) / 3 : Middle;
        if (outline is TriangleInReverse or PieInReverse)
        {
            positions.Reverse(1, positions.Count - 1);
        }

        positions.Add(positions[0]);
        var right = new Vector2(MathF.Cos(OutlineRotation), MathF.Sin(OutlineRotation));
        var up = new Vector2(-right.Y, right.X);
        return [.. positions.Select(position => CreatePathPoint(center + (right * (position - center).X) + (up * (position - center).Y), DashedBorderWidth * 2))];
    }

    private static void AddCurve(
        List<Vector2> positions,
        Vector2 center,
        Vector2 radii,
        float startDegrees,
        float endDegrees)
    {
        const int stepCount = 360;
        for (var step = 0; step <= stepCount; step++)
        {
            var angle = float.Lerp(startDegrees, endDegrees, (float)step / stepCount) * MathF.PI / 180;
            positions.Add(center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radii));
        }
    }

    private static void AddPointsOfStar(
        List<Vector2> positions,
        float radius,
        float innerRadius,
        int pointCount,
        float cornerRadius)
    {
        var corners = new Vector2[2 * pointCount];
        for (var index = 0; index < corners.Length; index++)
        {
            var angle = (MathF.PI / 2) + (index * MathF.PI / pointCount);
            corners[index] = Middle + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (index % 2 == 0 ? radius : innerRadius));
        }

        AddRoundCorners(positions, corners, cornerRadius);
    }

    private static void AddArcsOfBluntStar(List<Vector2> positions)
    {
        const float centerToArc = 5.148f;
        const int pointCount = 5;
        for (var point = 0; point <= pointCount; point++)
        {
            var degrees = 90 + (point * 360f / pointCount);
            var toPoint = new Vector2(MathF.Cos(degrees * MathF.PI / 180), MathF.Sin(degrees * MathF.PI / 180));
            var arc = new List<Vector2>();
            AddCurve(
                arc,
                Middle + (toPoint * centerToArc),
                new Vector2(12),
                point == 0 ? degrees : degrees - 90,
                point == pointCount ? degrees : degrees + 90);
            var cosineToNotch = MathF.Cos(MathF.PI / pointCount);
            positions.AddRange(arc.Where(position => Vector2.Dot(Vector2.Normalize(position - Middle), toPoint) >= cosineToNotch));
        }
    }

    private static void AddRoundCorners(
        List<Vector2> positions,
        ReadOnlySpan<Vector2> corners,
        float radius)
    {
        for (var index = 0; index <= corners.Length; index++)
        {
            var corner = corners[index % corners.Length];
            var before = Vector2.Normalize(corner - corners[(index + corners.Length - 1) % corners.Length]);
            var after = Vector2.Normalize(corners[(index + 1) % corners.Length] - corner);
            var turn = MathF.Asin((before.X * after.Y) - (before.Y * after.X));
            turn = turn > 0 && Vector2.Dot(before, after) < 0 ? MathF.PI - turn : turn;
            if (turn <= 0 || radius == 0)
            {
                positions.Add(corner);
                continue;
            }

            var center = corner + ((after - before) * radius / ((before.X * after.Y) - (before.Y * after.X)));
            var middle = (MathF.Atan2(after.Y, after.X) * 180 / MathF.PI) - 90 - (turn * 90 / MathF.PI);
            var halfTurn = turn * 90 / MathF.PI;
            AddCurve(
                positions,
                center,
                new Vector2(radius),
                index == 0 ? middle : middle - halfTurn,
                index == corners.Length ? middle : middle + halfTurn);
        }
    }

    private void AddArcs(
        ShapePlane plane,
        float radius,
        float width,
        ShapeCap cap,
        in ShapeOptions options)
    {
        for (var index = 0; index < 6; index++)
        {
            var start = (index + 0.2f) * MathF.Tau / 6;
            _shapes.AddArc(
                plane,
                Vector2.Zero,
                radius,
                start,
                start + 0.4f,
                width,
                cap,
                options);
        }
    }

    private void AddOutlinedShape(
        int outline,
        in ShapeOptions options,
        ShapePlane plane = default)
    {
        const float degree = MathF.PI / 180;
        switch (outline)
        {
            case SharpRectangle:
                _shapes.AddRectangle(plane, Middle, new Vector2(40), 0, options);
                break;
            case RoundRectangle:
                var cornerRadii = new ShapeCorners
                {
                    BottomLeft = 8,
                    BottomRight = 6,
                    TopRight = 12,
                    TopLeft = 5
                };
                _shapes.AddRectangle(plane, Middle, new Vector2(44, 40), cornerRadii, options);
                break;
            case RectangleWithCuts:
                var cornerCuts = new ShapeCorners
                {
                    BottomLeft = 4,
                    BottomRight = 8,
                    TopRight = 12,
                    TopLeft = 16
                };
                _shapes.AddRectangleChamfered(plane, Middle, new Vector2(44, 40), cornerCuts, options);
                break;
            case Circle:
                _shapes.AddCircle(plane, Middle, 22, options);
                break;
            case WideEllipse:
                _shapes.AddEllipse(plane, Middle, new Vector2(28, 14), options);
                break;
            case TallEllipse:
                _shapes.AddEllipse(plane, Middle, new Vector2(14, 28), options);
                break;
            case TriangleInOrder:
                _shapes.AddTriangle(plane, First, Second, Third, 6, options);
                break;
            case TriangleInReverse:
                _shapes.AddTriangle(plane, First, Third, Second, 6, options);
                break;
            case Hexagon:
                _shapes.AddPolygon(plane, Middle, 24, 6, 0, options);
                break;
            case SharpStar:
                _shapes.AddStar(plane, Middle, 30, 16, 5, 0, options);
                break;
            case RoundStar:
                _shapes.AddStar(plane, Middle, 30, 16, 5, 5, options);
                break;
            case BluntStar:
                _shapes.AddStar(plane, Middle, 30, 16, 5, 12, options);
                break;
            case PieWithNotch:
                _shapes.AddPie(plane, Middle, 24, 20 * degree, 290 * degree, options);
                break;
            default:
                _shapes.AddPie(plane, Middle, 28, 110 * degree, 20 * degree, options);
                break;
        }
    }
}
