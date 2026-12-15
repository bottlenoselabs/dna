// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetGrid
{
    public const int SideCount = 6;
    public const int CellsPerEdge = 64;
    public const int CellsPerSide = CellsPerEdge * CellsPerEdge;
    public const int CellCount = SideCount * CellsPerSide;
    public const float RadiansPerCell = QuarterTurn / CellsPerEdge;

    private const float QuarterTurn = MathF.PI / 2;

    public static Vector3 GetCenter(int cell)
    {
        return GetDirection(cell, 0.5f, 0.5f);
    }

    public static Vector3 GetDirection(
        int cell,
        float fractionRight,
        float fractionUp)
    {
        var side = GetSide(cell / CellsPerSide);
        var column = cell % CellsPerEdge;
        var row = cell % CellsPerSide / CellsPerEdge;
        var right = MathF.Tan(GetAngle(column + fractionRight));
        var up = MathF.Tan(GetAngle(row + fractionUp));
        return Vector3.Normalize(side.Outwards + (side.Right * right) + (side.Up * up));
    }

    public static int GetCell(Vector3 direction)
    {
        var index = GetSideIndex(direction);
        var side = GetSide(index);
        var outwards = Vector3.Dot(direction, side.Outwards);
        var column = GetCellAlongEdge(Vector3.Dot(direction, side.Right) / outwards);
        var row = GetCellAlongEdge(Vector3.Dot(direction, side.Up) / outwards);
        return (index * CellsPerSide) + (row * CellsPerEdge) + column;
    }

    public static float GetArea(int cell)
    {
        var bottomLeft = GetDirection(cell, 0, 0);
        var bottomRight = GetDirection(cell, 1, 0);
        var topRight = GetDirection(cell, 1, 1);
        var topLeft = GetDirection(cell, 0, 1);
        return Vector3.Cross(topRight - bottomLeft, topLeft - bottomRight).Length() / 2;
    }

    public static PlanetNeighbors GetNeighbors(int cell)
    {
        return new PlanetNeighbors
        {
            Left = GetCell(GetDirection(cell, -0.5f, 0.5f)),
            Right = GetCell(GetDirection(cell, 1.5f, 0.5f)),
            Below = GetCell(GetDirection(cell, 0.5f, -0.5f)),
            Above = GetCell(GetDirection(cell, 0.5f, 1.5f))
        };
    }

    private static float GetAngle(float cellsAlongEdge)
    {
        return ((cellsAlongEdge / CellsPerEdge) - 0.5f) * QuarterTurn;
    }

    private static int GetCellAlongEdge(float tangent)
    {
        var fraction = (MathF.Atan(tangent) / QuarterTurn) + 0.5f;
        return Math.Clamp((int)(fraction * CellsPerEdge), 0, CellsPerEdge - 1);
    }

    private static int GetSideIndex(Vector3 direction)
    {
        var size = Vector3.Abs(direction);
        if (size.X >= size.Y && size.X >= size.Z)
        {
            return direction.X >= 0 ? 0 : 1;
        }

        if (size.Y >= size.Z)
        {
            return direction.Y >= 0 ? 2 : 3;
        }

        return direction.Z >= 0 ? 4 : 5;
    }

    private static PlanetSide GetSide(int index)
    {
        var axis = index / 2;
        var sign = index % 2 == 0 ? 1 : -1;
        var first = GetAxis((axis + 1) % 3);
        var second = GetAxis((axis + 2) % 3);
        return new PlanetSide
        {
            Outwards = GetAxis(axis) * sign,
            Right = sign > 0 ? first : second,
            Up = sign > 0 ? second : first
        };
    }

    private static Vector3 GetAxis(int index)
    {
        return index switch
        {
            0 => Vector3.UnitX,
            1 => Vector3.UnitY,
            _ => Vector3.UnitZ
        };
    }
}
