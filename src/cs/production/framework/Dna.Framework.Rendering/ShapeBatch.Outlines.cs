// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public partial struct ShapeBatch
{
    private const float ShareOfCircleBeforeItsRight = 3 / 8f;
    private const float LengthPerCutCorner = 2 - 1.41421356f;

    private static ReadOnlySpan<float> QuadraturePositions => [0.18343464f, 0.52553241f, 0.79666648f, 0.96028986f];

    private static ReadOnlySpan<float> QuadratureWeights => [0.36268378f, 0.31370665f, 0.22238103f, 0.10122854f];

    private static float GetRectangleLength(Vector2 halfSize, in Vector4 cornerRadii)
    {
        var radii = Vector4.Min(cornerRadii, new Vector4(Math.Min(halfSize.X, halfSize.Y)));
        return (4 * (halfSize.X + halfSize.Y)) - ((2 - (MathF.PI / 2)) * Vector4.Dot(radii, Vector4.One));
    }

    private static float GetRectangleChamferedLength(Vector2 halfSize, in Vector4 cornerCuts)
    {
        return (4 * (halfSize.X + halfSize.Y)) - (LengthPerCutCorner * Vector4.Dot(cornerCuts, Vector4.One));
    }

    private static float GetEllipseLength(Vector2 radii)
    {
        var largestRadius = Math.Max(radii.X, radii.Y);
        var smallestRadius = Math.Min(radii.X, radii.Y);
        var length = 0f;
        for (var index = 0; index < QuadraturePositions.Length; index++)
        {
            var position = QuadraturePositions[index];
            var beforeAndAfter = GetEllipseLengthPerRadian(largestRadius, smallestRadius, 1 - position) + GetEllipseLengthPerRadian(largestRadius, smallestRadius, 1 + position);
            length += QuadratureWeights[index] * beforeAndAfter;
        }

        return length * MathF.PI;
    }

    private static float GetEllipseLengthPerRadian(
        float largestRadius,
        float smallestRadius,
        float eighthsOfATurn)
    {
        var (sin, cos) = Maths.SinCos(eighthsOfATurn * MathF.PI / 4);
        return new Vector2(largestRadius * sin, smallestRadius * cos).Length();
    }

    private static Vector2 GetRadiiOfStarOutline(
        float radius,
        float innerRadius,
        float pointToNotchAngle,
        float scale,
        float cornerRadius)
    {
        var (sin, cos) = Maths.SinCos(pointToNotchAngle);
        var tipRadius = Math.Max(radius, innerRadius);
        var notchRadius = Math.Min(radius, innerRadius);
        var centerToArc = tipRadius * scale;
        var arcToNotchLine = centerToArc * sin;
        if (arcToNotchLine >= cornerRadius)
        {
            return new Vector2(radius, innerRadius);
        }

        var centerToCrossing = (centerToArc * cos) + MathF.Sqrt((cornerRadius * cornerRadius) - (arcToNotchLine * arcToNotchLine));
        var arcToCrossing = new Vector2((centerToCrossing * cos) - centerToArc, centerToCrossing * sin);
        var acrossSide = new Vector2(notchRadius * sin, tipRadius - (notchRadius * cos));
        if (arcToCrossing.Y * acrossSide.X >= arcToCrossing.X * acrossSide.Y)
        {
            return new Vector2(radius, innerRadius);
        }

        var centerToTip = centerToArc + (cornerRadius * cornerRadius / arcToCrossing.X);
        return radius > innerRadius ? new Vector2(centerToTip, centerToCrossing) : new Vector2(centerToCrossing, centerToTip);
    }

    private static float GetStarLength(
        Vector2 radii,
        float pointToNotchAngle,
        int pointCount,
        float cornerRadius)
    {
        var (sin, cos) = Maths.SinCos(pointToNotchAngle);
        var point = new Vector2(radii.X, 0);
        var notch = new Vector2(cos, sin) * radii.Y;
        var pointToNotch = notch - point;
        var alongNotch = Vector2.Normalize(new Vector2(-notch.Y, notch.X));
        var pointTurn = -pointToNotch.X / pointToNotch.Y;
        var notchTurn = ((pointToNotch.X * alongNotch.Y) - (pointToNotch.Y * alongNotch.X)) / Vector2.Dot(pointToNotch, alongNotch);
        var halfSide = pointToNotch.Length() - GetLengthLostToRounding(pointTurn, cornerRadius) - GetLengthLostToRounding(notchTurn, cornerRadius);
        return 2 * pointCount * halfSide;
    }

    private static float GetLengthLostToRounding(float tangentOfHalfTurn, float cornerRadius)
    {
        return tangentOfHalfTurn > 0 ? (tangentOfHalfTurn - Maths.Atan(tangentOfHalfTurn)) * cornerRadius : 0;
    }
}
