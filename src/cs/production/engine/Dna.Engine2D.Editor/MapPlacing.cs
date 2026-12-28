// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

internal static class MapPlacing
{
    private const float ColumnStep = 0.5f;

    private static readonly Vector2 PlacedFromPointer = new(0, -0.5f);

    public static Vector2 GetPlaceInTiles(in MapEditing editing, Vector2 position)
    {
        return (position - editing.BottomLeft) / editing.TileSize;
    }

    public static Aabb GetBox(
        in MapEditing editing,
        in MapKind kind,
        Vector2 place)
    {
        var position = editing.BottomLeft + (place * editing.TileSize);
        return new Aabb
        {
            Minimum = position + kind.Box.Minimum,
            Maximum = position + kind.Box.Maximum
        };
    }

    public static bool TryFindKind(
        in MapEditing editing,
        int kind,
        out int index)
    {
        for (index = 0; index < editing.Kinds.Count; index++)
        {
            if (editing.Kinds[index].Kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryFindEntityAt(
        in MapEditing editing,
        in Map map,
        Vector2 pointer,
        out int index)
    {
        var point = editing.BottomLeft + (pointer * editing.TileSize);
        for (index = map.Entities.Length - 1; index >= 0; index--)
        {
            ref readonly var entity = ref map.Entities[index];
            if (!TryFindKind(editing, entity.Kind, out var kind))
            {
                continue;
            }

            var box = GetBox(editing, editing.Kinds[kind], entity.Position);
            if (point.X >= box.Minimum.X && point.X < box.Maximum.X && point.Y >= box.Minimum.Y && point.Y < box.Maximum.Y)
            {
                return true;
            }
        }

        return false;
    }

    public static bool TryFindEntityOfKind(
        in Map map,
        int kind,
        out int index)
    {
        for (index = 0; index < map.Entities.Length; index++)
        {
            if (map.Entities[index].Kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    public static Vector2 GetNewPlace(Vector2 pointer)
    {
        return Snap(pointer + PlacedFromPointer);
    }

    public static Vector2 GetMovedPlace(Vector2 place, Vector2 pointerMovement)
    {
        var isMoved = Snap(pointerMovement) != Vector2.Zero;
        return isMoved ? Snap(place + pointerMovement) : place;
    }

    public static bool CanPlace(
        in MapEditing editing,
        in Map map,
        in MapKind kind,
        Vector2 place)
    {
        var box = GetBox(editing, kind, place);
        var minimum = GetPlaceInTiles(editing, box.Minimum);
        var maximum = GetPlaceInTiles(editing, box.Maximum);
        if (minimum.X < 0 || minimum.Y < 0 || maximum.X > map.ColumnCount || maximum.Y > map.RowCount)
        {
            return false;
        }

        for (var row = (int)minimum.Y; row < maximum.Y; row++)
        {
            for (var column = (int)minimum.X; column < maximum.X; column++)
            {
                if (map.GetShape(column, row) != TileShape.None)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static Vector2 Snap(Vector2 place)
    {
        return new Vector2(MathF.Round(place.X / ColumnStep) * ColumnStep, MathF.Round(place.Y));
    }
}
