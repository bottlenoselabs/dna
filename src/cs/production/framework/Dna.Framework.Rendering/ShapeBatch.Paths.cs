// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const int EndJoinShift = 2;
    private const int JoinMask = 3;
    private const int StartCapShift = 4;
    private const int EndCapShift = 6;
    private const int PreviousStartsStraight = 1 << 8;
    private const int NextEndsStraight = 1 << 9;

    public void AddPath(
        ShapePlane plane,
        ReadOnlySpan<Vector2> points,
        float width,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        AddPath(plane, new ShapePathPoints(points, width), path, options);
    }

    public void AddPath(
        ShapePlane plane,
        ReadOnlySpan<ShapePathPoint> points,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        AddPath(plane, new ShapePathPoints(points), path, options);
    }

    internal static Vector2 GetCenter(in ShapePathPoints points)
    {
        if (points.Count == 0)
        {
            return Vector2.Zero;
        }

        var minimum = points[0].Position;
        var maximum = minimum;
        for (var index = 1; index < points.Count; index++)
        {
            var position = points[index].Position;
            minimum = Vector2.Min(minimum, position);
            maximum = Vector2.Max(maximum, position);
        }

        return (minimum + maximum) / 2;
    }

    internal static int CountSegments(
        in ShapePathPoints points,
        Vector2 center,
        bool isClosed)
    {
        if (points.Count == 0)
        {
            return 0;
        }

        var count = 0;
        var first = points[0].Position - center;
        var start = first;
        for (var index = 1; index < points.Count; index++)
        {
            var end = points[index].Position - center;
            if (!IsSamePoint(start, end))
            {
                count++;
                start = end;
            }
        }

        return isClosed && !IsSamePoint(start, first) ? count + 1 : count;
    }

    internal static bool IsSamePoint(Vector2 first, Vector2 second)
    {
        return Vector2.DistanceSquared(first, second) == 0;
    }

    private static int GetVariant(
        in ShapePathOptions path,
        ShapeJoin startJoin,
        ShapeJoin endJoin)
    {
        var startCap = path.IsClosed ? ShapeCap.Round : path.StartCap;
        var endCap = path.IsClosed ? ShapeCap.Round : path.EndCap;
        var joins = (int)GetJoin(path, startJoin) | ((int)GetJoin(path, endJoin) << EndJoinShift);
        return joins | ((int)startCap << StartCapShift) | ((int)endCap << EndCapShift);
    }

    internal static ShapeJoin GetJoin(in ShapePathOptions path, ShapeJoin join)
    {
        var joinOrPaths = join == ShapeJoin.Default ? path.Join : join;
        return joinOrPaths == ShapeJoin.Default ? ShapeJoin.Round : joinOrPaths;
    }

    private static void ConnectSegments(
        Span<Shape> segments,
        in ShapePathOptions path,
        in ShapeDash dash)
    {
        var last = segments.Length - 1;
        var firstHalfWidth = segments[0].ClipMinimum.Y;
        var lastHalfWidth = segments[last].ClipMaximum.X;
        var kind = HasOneWidth(segments) ? ShapeKind.PathSegment : ShapeKind.PathSegmentTapered;
        var lengthBefore = 0f;
        for (var index = 0; index <= last; index++)
        {
            ref var segment = ref segments[index];
            var previous = index > 0 ? index - 1 : last;
            var next = index < last ? index + 1 : 0;
            var isStart = index == 0 && !path.IsClosed;
            var isEnd = index == last && !path.IsClosed;
            var previousPoint = segments[previous].KindValues;
            var nextPoint = segments[next].KindValues;
            segment.CornerRadii = new Vector4(previousPoint.X, previousPoint.Y, nextPoint.Z, nextPoint.W);
            segment.ClipMinimum.X = segments[previous].ClipMinimum.Y;
            segment.ClipMaximum.Y = segments[next].ClipMaximum.X;
            segment.OutsetPixels = firstHalfWidth;
            segment.HalfThickness = lastHalfWidth;
            segment.HalfSize = new Vector2(isStart ? 0 : previous - index, isEnd ? 0 : next - index);
            segment.DistanceRange = lengthBefore;
            segment.Kind = kind;
            lengthBefore += GetLength(segment);
        }

        if (last > 0 && !path.IsClosed)
        {
            segments[1].Variant |= path.StartCap == ShapeCap.Round ? 0 : PreviousStartsStraight;
            segments[last - 1].Variant |= path.EndCap == ShapeCap.Round ? 0 : NextEndsStraight;
        }

        if (!dash.IsSolid)
        {
            SetDash(
                segments,
                dash,
                lengthBefore,
                path.IsClosed);
        }

        var lengthAfter = 0f;
        for (var index = last; index >= 0; index--)
        {
            segments[index].Deviation = lengthAfter;
            lengthAfter += GetLength(segments[index]);
        }
    }

    private static bool HasOneWidth(ReadOnlySpan<Shape> segments)
    {
        var width = segments[0].ClipMinimum.Y;
        foreach (ref readonly var segment in segments)
        {
            if (segment.ClipMinimum.Y != width || segment.ClipMaximum.X != width)
            {
                return false;
            }
        }

        return true;
    }

    private static float GetLength(in Shape segment)
    {
        var startAndEnd = segment.KindValues;
        return Vector2.Distance(new Vector2(startAndEnd.X, startAndEnd.Y), new Vector2(startAndEnd.Z, startAndEnd.W));
    }

    private void AddPath(
        ShapePlane plane,
        in ShapePathPoints points,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        var center = GetCenter(points);
        var segmentCount = CountSegments(points, center, path.IsClosed);
        if (segmentCount == 0 || !HasRoom(plane, options, segmentCount) || !IsSharp(options))
        {
            return;
        }

        var first = points[0];
        var start = first;
        for (var index = 1; index < points.Count; index++)
        {
            var end = points[index];
            if (!IsSamePoint(start.Position - center, end.Position - center))
            {
                AddSegment(
                    plane,
                    center,
                    start,
                    end,
                    path,
                    options);
                start = end;
            }
        }

        if (path.IsClosed && !IsSamePoint(start.Position - center, first.Position - center))
        {
            AddSegment(
                plane,
                center,
                start,
                first,
                path,
                options);
        }

        ConnectSegments(_shapes.AsSpan()[^segmentCount..], path, options.Dash);
    }

    private void AddSegment(
        ShapePlane plane,
        Vector2 center,
        in ShapePathPoint start,
        in ShapePathPoint end,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        var startOnPath = start.Position - center;
        var endOnPath = end.Position - center;
        var segment = new Shape
        {
            Center = center,
            Right = Vector2.UnitX,
            KindValues = new Vector4(startOnPath.X, startOnPath.Y, endOnPath.X, endOnPath.Y),
            Variant = GetVariant(path, start.Join, end.Join)
        };
        Add(plane, ref segment, options);
        ref var added = ref _shapes.AsSpan()[^1];
        added.ClipMinimum = new Vector2(0, start.Width / 2);
        added.ClipMaximum = new Vector2(end.Width / 2, 0);
        added.Hue = path.MiterLimit == 0 ? ShapePathOptions.DefaultMiterLimit : path.MiterLimit;
    }
}
