// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int FewestSides = 3;
    private const int FewestPoints = 2;
    private const float HalfAngleOfAWholeTurn = MathF.PI - 1e-5f;

    public void AddEllipse(
        ShapePlane plane,
        Vector2 center,
        Vector2 radii,
        in ShapeOptions options)
    {
        var smallestRadius = Math.Min(radii.X, radii.Y);
        if (smallestRadius <= 0)
        {
            return;
        }

        var shape = new Shape
        {
            Center = center,
            HalfSize = radii,
            Right = Vector2.UnitX,
            HalfThickness = smallestRadius,
            Kind = ShapeKind.Ellipse
        };
        SetBorderDash(ref shape, options, GetEllipseLength(radii));
        Add(plane, ref shape, options);
    }

    public void AddRectangleChamfered(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        float cornerCut,
        in ShapeOptions options)
    {
        AddRectangleChamfered(
            plane,
            center,
            size,
            new Vector4(cornerCut),
            options);
    }

    public void AddRectangleChamfered(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        in ShapeCorners cornerCuts,
        in ShapeOptions options)
    {
        AddRectangleChamfered(
            plane,
            center,
            size,
            cornerCuts.FromBottomLeft,
            options);
    }

    public void AddTriangle(
        ShapePlane plane,
        Vector2 first,
        Vector2 second,
        Vector2 third,
        float cornerRadius,
        in ShapeOptions options)
    {
        if (!IsSharp(options))
        {
            return;
        }

        var firstToSecond = second - first;
        var firstToThird = third - first;
        var signedDoubleArea = (firstToSecond.X * firstToThird.Y) - (firstToSecond.Y * firstToThird.X);
        if (signedDoubleArea == 0)
        {
            return;
        }

        var largestRadius = GetRadiusInside(
            first,
            second,
            third,
            out var middleOfSides,
            out var perimeter);
        var center = (first + second + third) / 3;
        if (cornerRadius >= largestRadius)
        {
            var centerToCircle = middleOfSides - center;
            AddCircle(
                plane,
                center + Rotate(centerToCircle, options.Rotation),
                largestRadius,
                centerToCircle,
                signedDoubleArea < 0,
                options);
            return;
        }

        var scale = 1 - (Math.Max(cornerRadius, 0) / largestRadius);
        var centerToInset = (middleOfSides - center) * (1 - scale);
        var centerToFirst = (first - center) * scale;
        var centerToSecond = (second - center) * scale;
        var centerToThird = (third - center) * scale;
        var farthest = Vector2.Max(Vector2.Max(Vector2.Abs(centerToFirst), Vector2.Abs(centerToSecond)), Vector2.Abs(centerToThird));
        var isReversed = signedDoubleArea < 0;
        var end = isReversed ? centerToThird : centerToSecond;
        var shape = new Shape
        {
            Center = center + Rotate(centerToInset, options.Rotation),
            HalfSize = farthest + new Vector2(Math.Max(cornerRadius, 0)),
            Right = Vector2.UnitX,
            CornerRadii = new Vector4(Math.Max(cornerRadius, 0)),
            KindValues = new Vector4(centerToFirst.X, centerToFirst.Y, end.X, end.Y),
            HalfThickness = largestRadius,
            DistanceRange = centerToInset.X,
            Deviation = centerToInset.Y,
            Kind = ShapeKind.Triangle
        };
        SetBorderDash(
            ref shape,
            options,
            (perimeter * scale) + (MathF.Tau * shape.CornerRadii.X),
            0,
            isReversed);
        Add(plane, ref shape, options);
    }

    public void AddPolygon(
        ShapePlane plane,
        Vector2 center,
        float radius,
        int sideCount,
        float cornerRadius,
        in ShapeOptions options)
    {
        if (sideCount < FewestSides)
        {
            Checks.Fail("ShapeBatch.AddPolygon takes 3 sides or more."u8);
            return;
        }

        AddPoints(
            plane,
            center,
            radius,
            GetRadiusOfSides(radius, sideCount),
            sideCount,
            cornerRadius,
            options);
    }

    public void AddStar(
        ShapePlane plane,
        Vector2 center,
        float radius,
        float innerRadius,
        int pointCount,
        float cornerRadius,
        in ShapeOptions options)
    {
        if (pointCount < FewestPoints)
        {
            Checks.Fail("ShapeBatch.AddStar takes 2 points or more."u8);
            return;
        }

        AddPoints(
            plane,
            center,
            radius,
            innerRadius,
            pointCount,
            cornerRadius,
            options);
    }

    public void AddArc(
        ShapePlane plane,
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle,
        float width,
        ShapeCap cap,
        in ShapeOptions options)
    {
        if (!IsSharp(options))
        {
            return;
        }

        if (cap == ShapeCap.Square)
        {
            Checks.Fail("ShapeBatch.AddArc takes round or flat ends: only a path has square ones."u8);
            return;
        }

        var turn = Math.Clamp(endAngle - startAngle, -MathF.Tau, MathF.Tau);
        var halfAngle = Math.Abs(turn) / 2;
        var isWhole = halfAngle >= HalfAngleOfAWholeTurn;
        if (cap == ShapeCap.Flat && halfAngle == 0)
        {
            return;
        }

        var halfWidth = width / 2;
        var halfWidthOnPlane = options.WidthUnit == ShapeWidthUnit.Plane ? halfWidth : 0;
        var (middleSin, middleCos) = Maths.SinCos(startAngle + (turn / 2));
        var (endSin, endCos) = isWhole ? (0, -1) : Maths.SinCos(halfAngle);
        var isFlat = cap == ShapeCap.Flat && !isWhole;
        var shape = new Shape
        {
            Center = center,
            HalfSize = new Vector2(radius + halfWidthOnPlane),
            Right = new Vector2(middleCos, middleSin),
            KindValues = new Vector4(radius, halfWidthOnPlane, endCos, endSin),
            OutsetPixels = halfWidth - halfWidthOnPlane,
            HalfThickness = isFlat ? GetHalfChord(radius + halfWidthOnPlane, halfAngle) : halfWidthOnPlane,
            Kind = isFlat ? ShapeKind.FlatArc : ShapeKind.RoundArc
        };
        SetArcDash(
            ref shape,
            options.Dash,
            2 * halfAngle * radius,
            isWhole,
            endAngle < startAngle);
        Add(plane, ref shape, options);
    }

    public void AddPie(
        ShapePlane plane,
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle,
        in ShapeOptions options)
    {
        if (!IsSharp(options))
        {
            return;
        }

        var halfAngle = Math.Abs(endAngle - startAngle) / 2;
        if (halfAngle >= HalfAngleOfAWholeTurn)
        {
            AddCircle(
                plane,
                center,
                radius,
                Vector2.Zero,
                endAngle < startAngle,
                options);
            return;
        }

        if (halfAngle == 0)
        {
            return;
        }

        var halfRadius = radius / 2;
        var (middleSin, middleCos) = Maths.SinCos((startAngle + endAngle) / 2);
        var (endSin, endCos) = Maths.SinCos(halfAngle);
        var shape = new Shape
        {
            Center = center,
            HalfSize = new Vector2(radius),
            Right = new Vector2(middleCos, middleSin),
            KindValues = new Vector4(halfRadius, halfRadius, endCos, endSin),
            HalfThickness = GetHalfChord(radius, halfAngle),
            Kind = ShapeKind.FlatArc
        };
        SetBorderDash(
            ref shape,
            options,
            2 * radius * (1 + halfAngle),
            0,
            endAngle < startAngle);
        Add(plane, ref shape, options);
    }

    internal static float GetRadiusInside(
        Vector2 first,
        Vector2 second,
        Vector2 third,
        out Vector2 middleOfSides,
        out float perimeter)
    {
        var lengthAcrossFirst = Vector2.Distance(second, third);
        var lengthAcrossSecond = Vector2.Distance(third, first);
        var lengthAcrossThird = Vector2.Distance(first, second);
        perimeter = lengthAcrossFirst + lengthAcrossSecond + lengthAcrossThird;
        var firstToSecond = second - first;
        var firstToThird = third - first;
        var signedDoubleArea = (firstToSecond.X * firstToThird.Y) - (firstToSecond.Y * firstToThird.X);
        middleOfSides = perimeter > 0 ? ((first * lengthAcrossFirst) + (second * lengthAcrossSecond) + (third * lengthAcrossThird)) / perimeter : first;
        return perimeter > 0 ? Math.Abs(signedDoubleArea) / perimeter : 0;
    }

    internal static float GetRadiusOfSides(float radius, int sideCount)
    {
        return radius * Maths.Cos(MathF.PI / sideCount);
    }

    internal static float GetLargestCornerRadius(float radius, Vector2 notch)
    {
        var point = new Vector2(radius, 0);
        var sideLength = Vector2.Distance(point, notch);
        return sideLength > 0 ? point.X * notch.Y / sideLength : 0;
    }

    internal static Vector2 GetNotch(float innerRadius, int pointCount)
    {
        var (sin, cos) = Maths.SinCos(MathF.PI / pointCount);
        return new Vector2(cos, sin) * innerRadius;
    }

    private static float GetHalfChord(float radius, float halfAngle)
    {
        return radius * Maths.Sin(Math.Min(halfAngle, MathF.PI / 2));
    }

    private void AddRectangleChamfered(
        ShapePlane plane,
        Vector2 center,
        Vector2 size,
        in Vector4 cornerCuts,
        in ShapeOptions options)
    {
        var halfSize = size / 2;
        var largestCut = Math.Min(halfSize.X, halfSize.Y);
        var shape = new Shape
        {
            Center = center,
            HalfSize = halfSize,
            Right = Vector2.UnitX,
            KindValues = Vector4.Clamp(cornerCuts, Vector4.Zero, new Vector4(largestCut)),
            HalfThickness = largestCut,
            Kind = ShapeKind.RectangleChamfered
        };
        SetBorderDash(ref shape, options, GetRectangleChamferedLength(halfSize, shape.KindValues));
        Add(plane, ref shape, options);
    }

    private void AddPoints(
        ShapePlane plane,
        Vector2 center,
        float radius,
        float innerRadius,
        int pointCount,
        float cornerRadius,
        in ShapeOptions options)
    {
        if (!IsSharp(options))
        {
            return;
        }

        var pointToNotchAngle = MathF.PI / pointCount;
        var notch = GetNotch(innerRadius, pointCount);
        var largestRadius = GetLargestCornerRadius(radius, notch);
        if (largestRadius <= 0)
        {
            return;
        }

        if (cornerRadius >= largestRadius)
        {
            AddCircle(
                plane,
                center,
                largestRadius,
                options);
            return;
        }

        var insetRadius = Math.Max(cornerRadius, 0);
        var scale = 1 - (insetRadius / largestRadius);
        var outlineRadii = GetRadiiOfStarOutline(
            radius,
            innerRadius,
            pointToNotchAngle,
            scale,
            insetRadius);
        var shape = new Shape
        {
            Center = center,
            HalfSize = new Vector2((Math.Max(radius, innerRadius) * scale) + insetRadius),
            Right = Vector2.UnitY,
            CornerRadii = new Vector4(insetRadius, insetRadius, outlineRadii.X, outlineRadii.Y),
            KindValues = new Vector4(radius * scale, notch.X * scale, notch.Y * scale, pointToNotchAngle),
            HalfThickness = largestRadius,
            Kind = ShapeKind.Star
        };
        var length = GetStarLength(
            outlineRadii,
            pointToNotchAngle,
            pointCount,
            insetRadius);
        SetBorderDash(ref shape, options, length);
        Add(plane, ref shape, options);
    }
}
