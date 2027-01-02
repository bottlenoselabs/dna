// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

[PublicAPI]
public readonly partial struct ShapeBounds
{
    internal const float DeviationsInBlur = 3.5f;

    public Vector2 Minimum { get; init; }

    public Vector2 Maximum { get; init; }

    internal static ShapeBounds Nothing => new()
    {
        Minimum = new Vector2(float.MaxValue),
        Maximum = new Vector2(float.MinValue)
    };

    internal static ShapeBounds Everything => new()
    {
        Minimum = new Vector2(float.MinValue),
        Maximum = new Vector2(float.MaxValue)
    };

    internal bool IsEmpty => !(Maximum.X > Minimum.X && Maximum.Y > Minimum.Y);

    public static ShapeBounds CreateRectangle(
        Vector2 center,
        Vector2 size,
        float cornerRadius,
        in ShapeOptions options)
    {
        return CreateRectangle(
            center,
            size,
            new ShapeCorners(cornerRadius),
            options);
    }

    public static ShapeBounds CreateRectangle(
        Vector2 center,
        Vector2 size,
        in ShapeCorners cornerRadii,
        in ShapeOptions options)
    {
        var halfSize = Vector2.Max(size / 2, Vector2.Zero);
        var largestRadius = Math.Min(halfSize.X, halfSize.Y);
        var radii = Vector4.Clamp(cornerRadii.FromBottomLeft, Vector4.Zero, new Vector4(largestRadius));
        var right = ShapeBatch.Rotate(Vector2.UnitX, options.Rotation);
        return Nothing
            .With(center + Rotate(new Vector2(radii.X - halfSize.X, radii.X - halfSize.Y), right), radii.X)
            .With(center + Rotate(new Vector2(halfSize.X - radii.Y, radii.Y - halfSize.Y), right), radii.Y)
            .With(center + Rotate(new Vector2(halfSize.X - radii.Z, halfSize.Y - radii.Z), right), radii.Z)
            .With(center + Rotate(new Vector2(radii.W - halfSize.X, halfSize.Y - radii.W), right), radii.W)
            .WithBlur(options);
    }

    public static ShapeBounds CreateRectangleChamfered(
        Vector2 center,
        Vector2 size,
        float cornerCut,
        in ShapeOptions options)
    {
        return CreateRectangleChamfered(
            center,
            size,
            new ShapeCorners(cornerCut),
            options);
    }

    public static ShapeBounds CreateRectangleChamfered(
        Vector2 center,
        Vector2 size,
        in ShapeCorners cornerCuts,
        in ShapeOptions options)
    {
        var halfSize = Vector2.Max(size / 2, Vector2.Zero);
        var largestCut = Math.Min(halfSize.X, halfSize.Y);
        var cuts = Vector4.Clamp(cornerCuts.FromBottomLeft, Vector4.Zero, new Vector4(largestCut));
        var right = ShapeBatch.Rotate(Vector2.UnitX, options.Rotation);
        return Nothing
            .WithCutCorner(center, new Vector2(-halfSize.X, -halfSize.Y), cuts.X, right)
            .WithCutCorner(center, new Vector2(halfSize.X, -halfSize.Y), cuts.Y, right)
            .WithCutCorner(center, new Vector2(halfSize.X, halfSize.Y), cuts.Z, right)
            .WithCutCorner(center, new Vector2(-halfSize.X, halfSize.Y), cuts.W, right)
            .WithBlur(options);
    }

    public static ShapeBounds CreateCircle(
        Vector2 center,
        float radius,
        in ShapeOptions options)
    {
        return Nothing.With(center, radius).WithBlur(options);
    }

    public static ShapeBounds CreateEllipse(
        Vector2 center,
        Vector2 radii,
        in ShapeOptions options)
    {
        var right = ShapeBatch.Rotate(Vector2.UnitX, options.Rotation);
        var reach = new Vector2((radii * right).Length(), (radii * new Vector2(right.Y, right.X)).Length());
        return new ShapeBounds
        {
            Minimum = center - reach,
            Maximum = center + reach
        }.WithBlur(options);
    }

    public static ShapeBounds CreateLine(
        Vector2 start,
        Vector2 end,
        float width,
        in ShapeOptions options)
    {
        var center = (start + end) / 2;
        var centerToEnd = ShapeBatch.Rotate(end - center, options.Rotation);
        var halfWidth = GetHalfWidthOnPlane(width, options);
        return Nothing
            .With(center - centerToEnd, halfWidth)
            .With(center + centerToEnd, halfWidth)
            .WithBlur(options);
    }

    public static ShapeBounds CreateTriangle(
        Vector2 first,
        Vector2 second,
        Vector2 third,
        float cornerRadius,
        in ShapeOptions options)
    {
        var largestRadius = ShapeBatch.GetRadiusInside(
            first,
            second,
            third,
            out var middleOfSides,
            out _);
        var radius = Math.Clamp(cornerRadius, 0, largestRadius);
        var scale = largestRadius > 0 ? 1 - (radius / largestRadius) : 1;
        var center = (first + second + third) / 3;
        var right = ShapeBatch.Rotate(Vector2.UnitX, options.Rotation);
        var centerToMiddle = middleOfSides - center;
        return Nothing
            .With(center + Rotate(centerToMiddle + ((first - middleOfSides) * scale), right), radius)
            .With(center + Rotate(centerToMiddle + ((second - middleOfSides) * scale), right), radius)
            .With(center + Rotate(centerToMiddle + ((third - middleOfSides) * scale), right), radius);
    }

    public static ShapeBounds CreatePolygon(
        Vector2 center,
        float radius,
        int sideCount,
        float cornerRadius,
        in ShapeOptions options)
    {
        return CreateStar(
            center,
            radius,
            ShapeBatch.GetRadiusOfSides(radius, sideCount),
            sideCount,
            cornerRadius,
            options);
    }

    public static ShapeBounds CreateStar(
        Vector2 center,
        float radius,
        float innerRadius,
        int pointCount,
        float cornerRadius,
        in ShapeOptions options)
    {
        var largestRadius = ShapeBatch.GetLargestCornerRadius(radius, ShapeBatch.GetNotch(innerRadius, pointCount));
        if (!(largestRadius > 0))
        {
            return Nothing.With(center, 0);
        }

        var roundness = Math.Clamp(cornerRadius, 0, largestRadius);
        var scale = 1 - (roundness / largestRadius);
        var bounds = Nothing;
        for (var index = 0; index < 2 * pointCount; index++)
        {
            var angle = options.Rotation + (MathF.PI / 2) + (index * MathF.PI / pointCount);
            var distance = (index % 2 == 0 ? radius : innerRadius) * scale;
            bounds = bounds.With(center + (GetDirection(angle) * distance), roundness);
        }

        return bounds;
    }

    public static ShapeBounds CreateArc(
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle,
        float width,
        ShapeCap cap,
        in ShapeOptions options)
    {
        var halfWidth = GetHalfWidthOnPlane(width, options);
        var turn = Math.Clamp(endAngle - startAngle, -MathF.Tau, MathF.Tau);
        var start = startAngle + options.Rotation;
        var bounds = Nothing.WithArc(
            center,
            radius + halfWidth,
            start,
            start + turn);
        if (cap == ShapeCap.Flat)
        {
            return bounds.WithArc(
                center,
                Math.Max(radius - halfWidth, 0),
                start,
                start + turn);
        }

        return bounds
            .With(center + (GetDirection(start) * radius), halfWidth)
            .With(center + (GetDirection(start + turn) * radius), halfWidth);
    }

    public static ShapeBounds CreatePie(
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle,
        in ShapeOptions options)
    {
        return Nothing
            .With(center, 0)
            .WithArc(
                center,
                radius,
                startAngle + options.Rotation,
                endAngle + options.Rotation);
    }

    public bool Overlaps(ShapeBounds other)
    {
        var isApartAcross = Maximum.X <= other.Minimum.X || other.Maximum.X <= Minimum.X;
        var isApartUp = Maximum.Y <= other.Minimum.Y || other.Maximum.Y <= Minimum.Y;
        return !isApartAcross && !isApartUp;
    }

    private static Vector2 Rotate(Vector2 displacement, Vector2 right)
    {
        return (right * displacement.X) + (new Vector2(-right.Y, right.X) * displacement.Y);
    }

    private static Vector2 GetDirection(float angle)
    {
        var (sin, cos) = Maths.SinCos(angle);
        return new Vector2(cos, sin);
    }

    private static float GetHalfWidthOnPlane(float width, in ShapeOptions options)
    {
        return options.WidthUnit == ShapeWidthUnit.Plane ? Math.Max(width / 2, 0) : 0;
    }

    internal ShapeBounds With(in ShapeBounds other)
    {
        return new ShapeBounds
        {
            Minimum = Vector2.Min(Minimum, other.Minimum),
            Maximum = Vector2.Max(Maximum, other.Maximum)
        };
    }

    internal ShapeBounds Intersect(in ShapeBounds other)
    {
        return new ShapeBounds
        {
            Minimum = Vector2.Max(Minimum, other.Minimum),
            Maximum = Vector2.Min(Maximum, other.Maximum)
        };
    }

    internal ShapeBounds With(Vector2 center, float radius)
    {
        var reach = new Vector2(Math.Max(radius, 0));
        return new ShapeBounds
        {
            Minimum = Vector2.Min(center - reach, Minimum),
            Maximum = Vector2.Max(center + reach, Maximum)
        };
    }

    internal ShapeBounds Grow(float distance)
    {
        var reach = new Vector2(distance);
        return new ShapeBounds
        {
            Minimum = Minimum - reach,
            Maximum = Maximum + reach
        };
    }

    private ShapeBounds WithCutCorner(
        Vector2 center,
        Vector2 centerToCorner,
        float cut,
        Vector2 right)
    {
        var inward = new Vector2(-MathF.Sign(centerToCorner.X), -MathF.Sign(centerToCorner.Y)) * cut;
        return With(center + Rotate(centerToCorner + new Vector2(inward.X, 0), right), 0)
            .With(center + Rotate(centerToCorner + new Vector2(0, inward.Y), right), 0);
    }

    private ShapeBounds WithArc(
        Vector2 center,
        float radius,
        float startAngle,
        float endAngle)
    {
        var middle = GetDirection((startAngle + endAngle) / 2);
        var halfAngle = Math.Abs(endAngle - startAngle) / 2;
        var leastAlongMiddle = halfAngle < MathF.PI ? Maths.Cos(halfAngle) : -1;
        var bounds = With(center + (GetDirection(startAngle) * radius), 0)
            .With(center + (GetDirection(endAngle) * radius), 0);
        ReadOnlySpan<Vector2> farthest = [Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY];
        foreach (var direction in farthest)
        {
            if (Vector2.Dot(direction, middle) >= leastAlongMiddle)
            {
                bounds = bounds.With(center + (direction * radius), 0);
            }
        }

        return bounds;
    }

    private ShapeBounds WithBlur(in ShapeOptions options)
    {
        return Grow(options.Blur > 0 ? options.Blur * DeviationsInBlur : 0);
    }
}
