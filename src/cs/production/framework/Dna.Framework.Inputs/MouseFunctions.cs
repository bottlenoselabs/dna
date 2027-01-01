// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MouseFunctions
{
    private const float PointsFromEdge = 12;

    public static Vector2 KeepInside(
        Vector2 position,
        Vector2 size,
        Vector2 areaPosition,
        Vector2 areaSize)
    {
        var closest = Vector2.Min(new Vector2(PointsFromEdge), size / 2);
        var topLeft = closest;
        var bottomRight = size - closest;
        if (areaSize != Vector2.Zero)
        {
            topLeft = Vector2.Clamp(areaPosition, topLeft, bottomRight);
            bottomRight = Vector2.Clamp(areaPosition + areaSize, topLeft, bottomRight);
        }

        return Vector2.Clamp(position, topLeft, bottomRight);
    }

    public static Vector2 GetMovement(
        Vector2 pointerMovement,
        Vector2 lastPointer,
        Vector2 pointer)
    {
        var movementByDna = pointer - lastPointer;
        return pointerMovement - movementByDna;
    }
}
