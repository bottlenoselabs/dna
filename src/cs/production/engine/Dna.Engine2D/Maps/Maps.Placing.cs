// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public static partial class Maps
{
    private static readonly Vector4 ChosenKindColor = new(0.35f, 0.6f, 1, 1);
    private static readonly Vector4 OtherKindColor = new(0.6f, 0.6f, 0.65f, 1);

    public static void AddKind(
        World world,
        ReadOnlySpan<byte> name,
        in MapKindOptions options)
    {
        ref var editing = ref world.Get<MapEditing>();
        var kind = new MapKind
        {
            Kind = world.Get<Map>().AddKind(name),
            Box = options.Box,
            IsOnlyOne = options.IsOnlyOne
        };
        ArrayFrozenFunctions.Insert(ref editing.Kinds, editing.Kinds.Count, kind);
    }

    private static bool EditEntities(
        ref MapEditing editing,
        ref Map map,
        Vector2 pointer,
        bool isStrokeNew)
    {
        if (isStrokeNew && editing.Stroke == MapStroke.Erase)
        {
            return RemoveEntity(ref editing, ref map, editing.PressPlace);
        }

        if (editing.Stroke != MapStroke.Paint)
        {
            editing.PressPlace = pointer;
        }

        if (isStrokeNew || editing.Stroke != MapStroke.Paint)
        {
            Hold(ref editing, map);
        }

        editing.HeldPlace = editing.IsHeldNew
            ? MapPlacing.GetNewPlace(pointer)
            : MapPlacing.GetMovedPlace(map.Entities[editing.HeldIndex].Position, pointer - editing.PressPlace);
        editing.IsBlocked = !MapPlacing.CanPlace(
            editing,
            map,
            editing.Kinds[editing.HeldKind],
            editing.HeldPlace);
        return editing.Stroke == MapStroke.Paint
            && editing.IsStrokeReleased
            && !editing.IsBlocked
            && PutDown(ref editing, ref map);
    }

    private static void Hold(ref MapEditing editing, in Map map)
    {
        editing.HeldKind = editing.Kind;
        editing.IsHeldNew = !MapPlacing.TryFindEntityAt(
            editing,
            map,
            editing.PressPlace,
            out editing.HeldIndex);
        if (editing.IsHeldNew)
        {
            return;
        }

        _ = MapPlacing.TryFindKind(editing, map.Entities[editing.HeldIndex].Kind, out editing.HeldKind);
        if (editing.Stroke == MapStroke.Paint)
        {
            editing.Kind = editing.HeldKind;
        }
    }

    private static bool PutDown(ref MapEditing editing, ref Map map)
    {
        ref readonly var kind = ref editing.Kinds[editing.HeldKind];
        var entity = new MapEntity
        {
            Kind = kind.Kind,
            Position = editing.HeldPlace
        };
        var index = editing.HeldIndex;
        var isMoved = !editing.IsHeldNew || (kind.IsOnlyOne && MapPlacing.TryFindEntityOfKind(map, kind.Kind, out index));
        if (!isMoved)
        {
            editing.History.AddEntity(ref map, entity);
            return true;
        }

        if (map.Entities[index].Position == entity.Position)
        {
            return false;
        }

        editing.History.MoveEntity(ref map, index, entity);
        return true;
    }

    private static bool RemoveEntity(
        ref MapEditing editing,
        ref Map map,
        Vector2 pointer)
    {
        var isFound = MapPlacing.TryFindEntityAt(
            editing,
            map,
            pointer,
            out var index);
        if (!isFound || !MapPlacing.TryFindKind(editing, map.Entities[index].Kind, out var kind) || editing.Kinds[kind].IsOnlyOne)
        {
            return false;
        }

        editing.History.RemoveEntity(ref map, index);
        editing.IsHeldNew = true;
        return true;
    }

    private static void ShowKinds(in Map map, ref MapEditing editing)
    {
        if (editing.Kinds.IsEmpty || !Ui.BeginListBox("Entities"u8))
        {
            return;
        }

        for (var i = 0; i < editing.Kinds.Count; i++)
        {
            Ui.PushId(i);
            if (Ui.ListBoxRow(map.GetKindName(editing.Kinds[i].Kind), editing.Tool == MapTool.Entity && editing.Kind == i))
            {
                editing.Kind = i;
                editing.Tool = MapTool.Entity;
            }

            Ui.PopId();
        }

        Ui.EndListBox();
    }

    private static void AddEntitiesOverlay(in MapEditing editing, in Map map)
    {
        for (var i = 0; i < map.Entities.Length; i++)
        {
            ref readonly var entity = ref map.Entities[i];
            var isHeld = editing.IsMouseOverGame && !editing.IsHeldNew && editing.HeldIndex == i;
            if (!isHeld && MapPlacing.TryFindKind(editing, entity.Kind, out var kind))
            {
                var color = editing.Kind == kind ? ChosenKindColor : OtherKindColor;
                AddBox(MapPlacing.GetBox(editing, editing.Kinds[kind], entity.Position), color);
            }
        }

        if (editing.IsMouseOverGame)
        {
            var held = MapPlacing.GetBox(editing, editing.Kinds[editing.HeldKind], editing.HeldPlace);
            AddBox(held, editing.IsBlocked ? BlockedColor : BrushColor);
        }
    }

    private static void AddBox(in Aabb box, Vector4 color)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        corners[0] = box.Minimum;
        corners[1] = new Vector2(box.Maximum.X, box.Minimum.Y);
        corners[2] = box.Maximum;
        corners[3] = new Vector2(box.Minimum.X, box.Maximum.Y);
        Collision.AddPolygon(corners, color);
    }
}
