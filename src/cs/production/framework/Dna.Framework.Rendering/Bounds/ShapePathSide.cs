// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct ShapePathSide
{
    public Vector2 Direction;
    public float Sine;
    public float Cosine;

    public readonly bool IsCovered => Sine == 0 && Cosine == 0;

    public static ShapePathSide Create(
        Vector2 startToEnd,
        float startHalfWidth,
        float endHalfWidth,
        bool startsStraight,
        bool endsStraight)
    {
        var length = startToEnd.Length();
        var straightNarrowing = (startsStraight ? startHalfWidth : 0) - (endsStraight ? endHalfWidth : 0);
        var roundNarrowing = startHalfWidth - endHalfWidth - straightNarrowing;
        var sideLength = new Vector2(length, straightNarrowing).Length();
        if (Math.Abs(roundNarrowing) >= sideLength)
        {
            return new ShapePathSide { Direction = startToEnd / length };
        }

        var towardSide = new Vector2(length, straightNarrowing) / sideLength;
        var roundSine = roundNarrowing / sideLength;
        var roundCosine = MathF.Sqrt(1 - (roundSine * roundSine));
        return new ShapePathSide
        {
            Direction = startToEnd / length,
            Sine = (roundSine * towardSide.X) + (roundCosine * towardSide.Y),
            Cosine = (roundCosine * towardSide.X) - (roundSine * towardSide.Y)
        };
    }

    public static Vector2 GetJointToCorner(
        in ShapePathSide before,
        in ShapePathSide after,
        int side,
        out float halfTurnCosine)
    {
        var outwardBefore = before.GetOutward(side);
        var outwardAfter = after.GetOutward(side);
        var alongAfter = after.GetAlong(side);
        var isTurningUp = Vector2.Dot(before.GetAcross(), after.Direction) > 0;
        var isSideOfTurn = isTurningUp == side < 0;
        var isWider = after.Sine >= before.Sine;
        var isTurningAway = Vector2.Dot(outwardBefore, alongAfter) < 0;
        var isOutside = isSideOfTurn == isWider ? isSideOfTurn : isTurningAway;
        var bisector = outwardBefore + outwardAfter;
        var isPastHalfTurn = Vector2.Dot(before.GetAlong(side) - alongAfter, outwardBefore) < 0;
        halfTurnCosine = bisector.Length() / 2 * (isPastHalfTurn ? -1 : 1);
        if (!isOutside)
        {
            halfTurnCosine = 1;
            return outwardBefore;
        }

        return bisector / (2 * halfTurnCosine * halfTurnCosine);
    }

    public readonly Vector2 GetOutward(int side)
    {
        return (Direction * Sine) + (GetAcross() * (side * Cosine));
    }

    private readonly Vector2 GetAcross()
    {
        return new Vector2(-Direction.Y, Direction.X);
    }

    private readonly Vector2 GetAlong(int side)
    {
        return (Direction * Cosine) - (GetAcross() * (side * Sine));
    }
}
