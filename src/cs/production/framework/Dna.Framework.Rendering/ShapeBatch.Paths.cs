// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int StartCapShift = 2;
    private const int EndCapShift = 4;

    public void AddPath(
        ShapePlane plane,
        ReadOnlySpan<Vector2> points,
        float width,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        var center = GetCenter(points);
        var segmentCount = CountSegments(points, center, path.IsClosed);
        if (segmentCount == 0 || !HasRoom(plane, segmentCount))
        {
            return;
        }

        var halfWidth = width / 2;
        var halfWidthOnPlane = options.WidthUnit == ShapeWidthUnit.Plane ? halfWidth : 0;
        var segment = new Shape
        {
            Center = center,
            Variant = GetVariant(path),
            Hue = path.MiterLimit == 0 ? ShapePathOptions.DefaultMiterLimit : path.MiterLimit,
            OutsetPixels = halfWidth - halfWidthOnPlane,
            HalfThickness = halfWidthOnPlane,
            Kind = ShapeKind.PathSegment
        };
        var first = points[0] - center;
        var start = first;
        foreach (var point in points)
        {
            var end = point - center;
            if (!IsSamePoint(start, end))
            {
                AddSegment(
                    plane,
                    ref segment,
                    start,
                    end,
                    options);
                start = end;
            }
        }

        if (path.IsClosed && !IsSamePoint(start, first))
        {
            AddSegment(
                plane,
                ref segment,
                start,
                first,
                options);
        }

        ConnectSegments(_shapes.AsSpan()[^segmentCount..], path.IsClosed);
    }

    private static Vector2 GetCenter(ReadOnlySpan<Vector2> points)
    {
        if (points.IsEmpty)
        {
            return Vector2.Zero;
        }

        var minimum = points[0];
        var maximum = points[0];
        foreach (var point in points)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        return (minimum + maximum) / 2;
    }

    private static int CountSegments(
        ReadOnlySpan<Vector2> points,
        Vector2 center,
        bool isClosed)
    {
        if (points.IsEmpty)
        {
            return 0;
        }

        var count = 0;
        var first = points[0] - center;
        var start = first;
        foreach (var point in points)
        {
            var end = point - center;
            if (!IsSamePoint(start, end))
            {
                count++;
                start = end;
            }
        }

        return isClosed && !IsSamePoint(start, first) ? count + 1 : count;
    }

    private static bool IsSamePoint(Vector2 first, Vector2 second)
    {
        return Vector2.DistanceSquared(first, second) == 0;
    }

    private static int GetVariant(in ShapePathOptions path)
    {
        var startCap = path.IsClosed ? ShapeCap.Round : path.StartCap;
        var endCap = path.IsClosed ? ShapeCap.Round : path.EndCap;
        return (int)path.Join | ((int)startCap << StartCapShift) | ((int)endCap << EndCapShift);
    }

    private static void ConnectSegments(Span<Shape> segments, bool isClosed)
    {
        var last = segments.Length - 1;
        var lengthBefore = 0f;
        for (var index = 0; index <= last; index++)
        {
            ref var segment = ref segments[index];
            var previous = index > 0 ? index - 1 : last;
            var next = index < last ? index + 1 : 0;
            var isStart = index == 0 && !isClosed;
            var isEnd = index == last && !isClosed;
            var previousPoint = segments[previous].KindValues;
            var nextPoint = segments[next].KindValues;
            segment.CornerRadii = new Vector4(previousPoint.X, previousPoint.Y, nextPoint.Z, nextPoint.W);
            segment.HalfSize = new Vector2(isStart ? 0 : previous - index, isEnd ? 0 : next - index);
            segment.DistanceRange = lengthBefore;
            lengthBefore += GetLength(segment);
        }

        var lengthAfter = 0f;
        for (var index = last; index >= 0; index--)
        {
            segments[index].Deviation = lengthAfter;
            lengthAfter += GetLength(segments[index]);
        }
    }

    private static float GetLength(in Shape segment)
    {
        var startAndEnd = segment.KindValues;
        return Vector2.Distance(new Vector2(startAndEnd.X, startAndEnd.Y), new Vector2(startAndEnd.Z, startAndEnd.W));
    }

    private void AddSegment(
        ShapePlane plane,
        ref Shape segment,
        Vector2 start,
        Vector2 end,
        in ShapeOptions options)
    {
        segment.Right = Vector2.UnitX;
        segment.KindValues = new Vector4(start.X, start.Y, end.X, end.Y);
        Add(plane, ref segment, options);
    }
}
