// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public static partial class Maps
{
    public static bool HandleEvent(
        World world,
        in InputEvent inputEvent,
        bool isForUi)
    {
        ref var editing = ref world.Get<MapEditing>();
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                MoveMouse(ref editing, inputEvent.MousePosition, isForUi);
                return false;
            case InputEventType.MouseButtonDown when !isForUi && editing.IsShown && editing.IsPainting:
                MoveMouse(ref editing, inputEvent.MousePosition, false);
                return Press(ref editing, inputEvent.MouseButton);
            case InputEventType.MouseButtonUp:
                MoveMouse(ref editing, inputEvent.MousePosition, isForUi);
                editing.IsStrokeReleased |= editing.Stroke != MapStroke.None && editing.Stroke == GetStroke(inputEvent.MouseButton);
                return false;
            case InputEventType.KeyDown:
            case InputEventType.KeyRepeat:
                TrackModifiers(ref editing, inputEvent.Key, true);
                return !isForUi && AskWithKey(ref editing, inputEvent.Key);
            case InputEventType.KeyUp:
                TrackModifiers(ref editing, inputEvent.Key, false);
                return false;
            default:
                return false;
        }
    }

    public static bool Paint(
        World world,
        Camera camera,
        in GpuViewport gameArea,
        ReadOnlySpan<Aabb> keptClear)
    {
        ref readonly var map = ref world.Get<Map>();
        ref var editing = ref world.Get<MapEditing>();
        var isChanged = UndoOrRedo(ref editing, map);
        if (!editing.IsShown || !editing.IsPainting)
        {
            editing.Stroke = MapStroke.None;
            return isChanged;
        }

        if (editing.IsStrokeNew)
        {
            editing.FirstCell = GetCellAt(
                editing,
                camera,
                gameArea,
                editing.PressPosition);
            editing.LastCell = editing.FirstCell;
            editing.IsStrokeNew = false;
            editing.History.EndStroke();
        }

        var cell = GetCellAt(
            editing,
            camera,
            gameArea,
            editing.MousePosition);
        if (editing.Stroke == MapStroke.Erase || editing.Tool == MapTool.Tile)
        {
            isChanged |= PaintTiles(
                ref editing,
                map,
                cell,
                keptClear);
        }
        else
        {
            isChanged |= PaintSlope(
                ref editing,
                map,
                cell,
                keptClear);
        }

        editing.LastCell = cell;
        if (editing.IsStrokeReleased)
        {
            editing.Stroke = MapStroke.None;
            editing.IsStrokeReleased = false;
        }

        return isChanged;
    }

    private static bool PaintTiles(
        ref MapEditing editing,
        in Map map,
        MapCell cell,
        ReadOnlySpan<Aabb> keptClear)
    {
        var tile = editing.Stroke == MapStroke.Erase ? 0 : editing.Tile;
        editing.IsBlocked = !MapPainting.CanPaint(
            map,
            editing,
            cell.Column,
            cell.Row,
            tile,
            keptClear);
        return editing.Stroke != MapStroke.None && MapPainting.PaintLine(
            ref editing.History,
            map,
            editing,
            editing.LastCell,
            cell,
            tile,
            keptClear);
    }

    private static bool PaintSlope(
        ref MapEditing editing,
        in Map map,
        MapCell cell,
        ReadOnlySpan<Aabb> keptClear)
    {
        editing.FirstCell = editing.Stroke == MapStroke.None ? cell : editing.FirstCell;
        var slope = MapPainting.GetSlope(
            map,
            editing.FirstCell,
            cell,
            editing.Tool == MapTool.SteepSlope);
        editing.IsBlocked = !MapPainting.CanPaintSlope(
            map,
            editing,
            slope,
            keptClear);
        return editing.IsStrokeReleased && MapPainting.PaintSlope(
            ref editing.History,
            map,
            editing,
            slope,
            keptClear);
    }

    private static bool UndoOrRedo(ref MapEditing editing, in Map map)
    {
        var isUndone = editing.IsUndoAsked && editing.Stroke == MapStroke.None && editing.History.CanUndo;
        var isRedone = editing.IsRedoAsked && editing.Stroke == MapStroke.None && editing.History.CanRedo;
        editing.IsUndoAsked = false;
        editing.IsRedoAsked = false;
        if (isUndone)
        {
            editing.History.Undo(map);
        }
        else if (isRedone)
        {
            editing.History.Redo(map);
        }

        return isUndone || isRedone;
    }

    private static MapCell GetCellAt(
        in MapEditing editing,
        Camera camera,
        in GpuViewport gameArea,
        Vector2 mousePosition)
    {
        var position = camera.GetWorldPosition(mousePosition - gameArea.Position, gameArea.Size);
        return MapPainting.GetCell(editing, position);
    }

    private static void MoveMouse(
        ref MapEditing editing,
        Vector2 position,
        bool isForUi)
    {
        editing.IsMouseOverGame = !isForUi;
        if (!isForUi)
        {
            editing.MousePosition = position;
        }
    }

    private static bool Press(ref MapEditing editing, MouseButton button)
    {
        var stroke = GetStroke(button);
        if (stroke == MapStroke.None)
        {
            return false;
        }

        if (editing.Stroke == MapStroke.None)
        {
            editing.Stroke = stroke;
            editing.PressPosition = editing.MousePosition;
            editing.IsStrokeNew = true;
            editing.IsStrokeReleased = false;
        }

        return true;
    }

    private static MapStroke GetStroke(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => MapStroke.Paint,
            MouseButton.Right => MapStroke.Erase,
            _ => MapStroke.None
        };
    }

    private static void TrackModifiers(
        ref MapEditing editing,
        Key key,
        bool isDown)
    {
        switch (key)
        {
            case Key.LeftShift:
            case Key.RightShift:
                editing.IsShiftDown = isDown;
                break;
            case Key.LeftSuper:
            case Key.RightSuper:
            case Key.LeftControl:
            case Key.RightControl:
                editing.IsCommandDown = isDown;
                break;
        }
    }

    private static bool AskWithKey(ref MapEditing editing, Key key)
    {
        if (key != Key.Z || !editing.IsCommandDown || !editing.IsShown)
        {
            return false;
        }

        editing.IsRedoAsked = editing.IsShiftDown;
        editing.IsUndoAsked = !editing.IsShiftDown;
        return true;
    }
}
