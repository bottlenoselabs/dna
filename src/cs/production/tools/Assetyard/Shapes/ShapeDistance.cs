// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Numerics;

namespace bottlenoselabs.Assetyard;

internal static class ShapeDistance
{
    public static float GetDistance(List<Shape> shapes, Vector2 point)
    {
        var distance = float.MaxValue;
        foreach (var shape in shapes)
        {
            if (shape.StrokeWidth > 0)
            {
                var toPath = GetDistanceToLines(shape, point, false);
                distance = MathF.Min(distance, toPath - (shape.StrokeWidth / 2));
            }

            if (shape.IsFilled)
            {
                var toEdge = GetDistanceToLines(shape, point, true);
                distance = MathF.Min(distance, IsInside(shape, point) ? -toEdge : toEdge);
            }
        }

        return distance;
    }

    public static byte GetValue(float texelsOutside, float distanceRange)
    {
        var value = 0.5f - (texelsOutside / distanceRange);
        return (byte)MathF.Round(Math.Clamp(value, 0, 1) * byte.MaxValue);
    }

    private static float GetDistanceToLines(
        Shape shape,
        Vector2 point,
        bool isEverySubpathClosed)
    {
        var distance = float.MaxValue;
        foreach (var subpath in shape.Subpaths)
        {
            var points = subpath.Points;
            for (var index = 1; index < points.Count; index++)
            {
                distance = MathF.Min(distance, GetDistanceToLine(points[index - 1], points[index], point));
            }

            if (points.Count > 1 && (isEverySubpathClosed || subpath.IsClosed))
            {
                distance = MathF.Min(distance, GetDistanceToLine(points[^1], points[0], point));
            }
        }

        return distance;
    }

    private static float GetDistanceToLine(
        Vector2 start,
        Vector2 end,
        Vector2 point)
    {
        var startToEnd = end - start;
        var lengthSquared = startToEnd.LengthSquared();
        var along = lengthSquared > 0 ? Math.Clamp(Vector2.Dot(point - start, startToEnd) / lengthSquared, 0, 1) : 0;
        return Vector2.Distance(point, start + (startToEnd * along));
    }

    private static bool IsInside(Shape shape, Vector2 point)
    {
        var turns = 0;
        foreach (var subpath in shape.Subpaths)
        {
            var points = subpath.Points;
            for (var index = 0; index < points.Count; index++)
            {
                turns += GetTurn(points[index], points[(index + 1) % points.Count], point);
            }
        }

        return turns != 0;
    }

    private static int GetTurn(
        Vector2 start,
        Vector2 end,
        Vector2 point)
    {
        var startToEnd = end - start;
        var startToPoint = point - start;
        var side = (startToEnd.X * startToPoint.Y) - (startToEnd.Y * startToPoint.X);
        if (start.Y <= point.Y && end.Y > point.Y && side > 0)
        {
            return 1;
        }

        if (start.Y > point.Y && end.Y <= point.Y && side < 0)
        {
            return -1;
        }

        return 0;
    }
}
