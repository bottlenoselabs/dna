// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Shapes;

internal static partial class Gallery
{
    private const int CurvePointCount = 48;
    private const float CurveTurns = 1.1f;
    private const float CurveStart = 0.35f;
    private const float CurveWidth = 0.12f;
    private const float CurveEndWidth = 0.2f;

    private static void AddPath(
        ref ShapeBatch shapes,
        int index,
        Vector2 center,
        in ShapeOptions options)
    {
        Span<Vector2> corners = [center + new Vector2(-0.26f, -0.26f), center + new Vector2(-0.12f, 0.24f), center + new Vector2(0.08f, -0.2f), center + new Vector2(0.26f, 0.1f)];
        Span<Vector2> closedCorners = [center + new Vector2(-0.24f, -0.2f), center + new Vector2(0.24f, -0.2f), center + new Vector2(0.06f, 0.2f)];
        switch (index)
        {
            case 14:
                shapes.AddPath(
                    default,
                    corners,
                    Width,
                    CreatePath(ShapeJoin.Round, ShapeCap.Round),
                    options);
                break;
            case 15:
                shapes.AddPath(
                    default,
                    corners,
                    Width,
                    CreatePath(ShapeJoin.Miter, ShapeCap.Flat),
                    options);
                break;
            case 16:
                shapes.AddPath(
                    default,
                    corners,
                    Width,
                    CreatePath(ShapeJoin.Bevel, ShapeCap.Square),
                    options);
                break;
            case 17:
                shapes.AddPath(
                    default,
                    closedCorners,
                    CurveWidth,
                    new ShapePathOptions { IsClosed = true },
                    options);
                break;
            case 18:
                var closed = new ShapePathOptions
                {
                    Join = ShapeJoin.Miter,
                    IsClosed = true
                };
                shapes.AddPath(
                    default,
                    closedCorners,
                    CurveWidth,
                    closed,
                    options);
                break;
            case 19:
                AddCurve(
                    ref shapes,
                    center,
                    CreatePath(ShapeJoin.Round, ShapeCap.Round),
                    options);
                break;
            case 20:
                AddCurve(
                    ref shapes,
                    center,
                    CreatePath(ShapeJoin.Round, ShapeCap.Flat),
                    options);
                break;
            case 21:
                shapes.AddPath(
                    default,
                    corners,
                    Width,
                    CreatePath(ShapeJoin.Round, ShapeCap.Round),
                    MakeSeeThrough(options));
                break;
            case 22:
                AddTaperedCurve(ref shapes, center, options);
                break;
            default:
                AddBolt(ref shapes, center, options);
                break;
        }
    }

    private static void AddTaperedCurve(
        ref ShapeBatch shapes,
        Vector2 center,
        in ShapeOptions options)
    {
        Span<ShapePathPoint> points = stackalloc ShapePathPoint[CurvePointCount];
        for (var index = 0; index < points.Length; index++)
        {
            var share = index / (points.Length - 1f);
            points[index] = new ShapePathPoint
            {
                Position = center + GetCurvePoint(share),
                Width = share * CurveEndWidth
            };
        }

        shapes.AddPath(
            default,
            points,
            default,
            options);
    }

    private static void AddBolt(
        ref ShapeBatch shapes,
        Vector2 center,
        in ShapeOptions options)
    {
        Span<ShapePathPoint> points =
        [
            CreatePoint(center + new Vector2(-0.3f, -0.24f), Width / 2, ShapeJoin.Default),
            CreatePoint(center + new Vector2(-0.14f, 0.2f), Width, ShapeJoin.Miter),
            CreatePoint(center + new Vector2(0.06f, -0.16f), Width, ShapeJoin.Round),
            CreatePoint(center + new Vector2(0.3f, 0.26f), 0, ShapeJoin.Default)
        ];
        shapes.AddPath(
            default,
            points,
            CreatePath(ShapeJoin.Round, ShapeCap.Flat),
            options);
    }

    private static ShapePathPoint CreatePoint(
        Vector2 position,
        float width,
        ShapeJoin join)
    {
        return new ShapePathPoint
        {
            Position = position,
            Width = width,
            Join = join
        };
    }

    private static Vector2 GetCurvePoint(float share)
    {
        var radius = (CurveStart + (share * (1 - CurveStart))) * (Radius - (CurveWidth / 2));
        var (sin, cos) = Maths.SinCos(share * CurveTurns * MathF.Tau);
        return new Vector2(cos, sin) * radius;
    }

    private static void AddCurve(
        ref ShapeBatch shapes,
        Vector2 center,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        Span<Vector2> points = stackalloc Vector2[CurvePointCount];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = center + GetCurvePoint(index / (points.Length - 1f));
        }

        shapes.AddPath(
            default,
            points,
            CurveWidth,
            path,
            options);
    }

    private static ShapePathOptions CreatePath(ShapeJoin join, ShapeCap cap)
    {
        return new ShapePathOptions
        {
            Join = join,
            StartCap = cap,
            EndCap = cap
        };
    }

    private static ShapeOptions MakeSeeThrough(in ShapeOptions options)
    {
        return new ShapeOptions
        {
            Color = Fade(options.Color),
            BorderColor = Fade(options.BorderColor),
            BorderWidth = options.BorderWidth,
            WidthUnit = options.WidthUnit,
            Rotation = options.Rotation
        };
    }

    private static Color Fade(Color color)
    {
        return new Color(
            color.R,
            color.G,
            color.B,
            (byte)(color.A / 2));
    }
}
