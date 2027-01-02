// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public readonly partial struct ShapeBounds
{
    private const float LeastOfMiterLimit = 1 - 1e-4f;

    public static ShapeBounds CreatePath(
        ReadOnlySpan<Vector2> points,
        float width,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        return CreatePath(new ShapePathPoints(points, width), path, options);
    }

    public static ShapeBounds CreatePath(
        ReadOnlySpan<ShapePathPoint> points,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        return CreatePath(new ShapePathPoints(points), path, options);
    }

    private static ShapeBounds CreatePath(
        in ShapePathPoints points,
        in ShapePathOptions path,
        in ShapeOptions options)
    {
        var center = ShapeBatch.GetCenter(points);
        var segmentCount = ShapeBatch.CountSegments(points, center, path.IsClosed);
        if (segmentCount == 0)
        {
            return Nothing.With(center, 0);
        }

        var right = ShapeBatch.Rotate(Vector2.UnitX, options.Rotation);
        var miterLimit = path.MiterLimit == 0 ? ShapePathOptions.DefaultMiterLimit : path.MiterLimit;
        var bounds = Nothing;
        var start = points[0];
        var previousSide = default(ShapePathSide);
        var segment = 0;
        var lastSegment = path.IsClosed ? segmentCount : segmentCount - 1;
        for (var index = 1; segment <= lastSegment; index++)
        {
            var end = points[index % points.Count];
            if (ShapeBatch.IsSamePoint(start.Position - center, end.Position - center))
            {
                continue;
            }

            var isStart = segment == 0 && !path.IsClosed;
            var isEnd = segment == lastSegment && !path.IsClosed;
            var startHalfWidth = GetHalfWidthOnPlane(start.Width, options);
            var endHalfWidth = GetHalfWidthOnPlane(end.Width, options);
            var side = ShapePathSide.Create(
                Rotate(end.Position - start.Position, right),
                startHalfWidth,
                endHalfWidth,
                isStart && path.StartCap != ShapeCap.Round,
                isEnd && path.EndCap != ShapeCap.Round);
            var startOnPlane = center + Rotate(start.Position - center, right);
            if (isStart)
            {
                bounds = bounds.WithCap(
                    startOnPlane,
                    -side.Direction * startHalfWidth,
                    path.StartCap);
            }
            else if (segment == 0)
            {
                bounds = bounds.WithJoin(
                    startOnPlane,
                    startHalfWidth,
                    side,
                    side,
                    ShapeJoin.Bevel,
                    miterLimit);
            }
            else
            {
                bounds = bounds.WithJoin(
                    startOnPlane,
                    startHalfWidth,
                    previousSide,
                    side,
                    ShapeBatch.GetJoin(path, start.Join),
                    miterLimit);
            }

            if (isEnd)
            {
                bounds = bounds.WithCap(
                    center + Rotate(end.Position - center, right),
                    side.Direction * endHalfWidth,
                    path.EndCap);
            }

            previousSide = side;
            start = end;
            segment++;
        }

        return bounds;
    }

    private ShapeBounds WithCap(
        Vector2 end,
        Vector2 endToSquare,
        ShapeCap cap)
    {
        if (cap == ShapeCap.Round)
        {
            return With(end, endToSquare.Length());
        }

        var across = new Vector2(-endToSquare.Y, endToSquare.X);
        var bounds = With(end - across, 0).With(end + across, 0);
        if (cap == ShapeCap.Flat)
        {
            return bounds;
        }

        return bounds
            .With(end + endToSquare - across, 0)
            .With(end + endToSquare + across, 0);
    }

    private ShapeBounds WithJoin(
        Vector2 joint,
        float halfWidth,
        in ShapePathSide before,
        in ShapePathSide after,
        ShapeJoin join,
        float miterLimit)
    {
        if (join == ShapeJoin.Round || before.IsCovered || after.IsCovered)
        {
            return With(joint, halfWidth);
        }

        var bounds = this;
        for (var side = -1; side <= 1; side += 2)
        {
            var jointToCorner = ShapePathSide.GetJointToCorner(
                before,
                after,
                side,
                out var halfTurnCosine);
            if (halfTurnCosine < 0)
            {
                return With(joint, halfWidth);
            }

            bounds = bounds
                .With(joint + (before.GetOutward(side) * halfWidth), 0)
                .With(joint + (after.GetOutward(side) * halfWidth), 0);
            if (join == ShapeJoin.Miter && halfTurnCosine * miterLimit >= LeastOfMiterLimit)
            {
                bounds = bounds.With(joint + (jointToCorner * halfWidth), 0);
            }
        }

        return bounds;
    }
}
