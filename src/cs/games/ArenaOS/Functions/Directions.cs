// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.ArenaOS;

internal static class Directions
{
    public static Vector2 TurnToward(
        Vector2 direction,
        Vector2 target,
        Vector2 mostTurn)
    {
        var cos = Vector2.Dot(direction, target);
        var sin = (direction.X * target.Y) - (direction.Y * target.X);
        if (cos >= mostTurn.X)
        {
            return target;
        }

        var turn = sin < 0 ? new Vector2(mostTurn.X, -mostTurn.Y) : mostTurn;
        var turned = new Vector2((direction.X * turn.X) - (direction.Y * turn.Y), (direction.X * turn.Y) + (direction.Y * turn.X));
        return Vector2.Normalize(turned);
    }
}
