// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

public static partial class Maps
{
    public static void HandleEvent(
        World world,
        in InputEvent inputEvent,
        bool isForUi)
    {
        ref var editing = ref world.Get<MapEditing>();
        switch (inputEvent.Type)
        {
            case InputEventType.MouseMove:
                MoveMouse(ref editing, inputEvent.MousePosition, isForUi);
                break;
            case InputEventType.MouseButtonDown when !isForUi && editing.IsShown && editing.IsEditing:
                MoveMouse(ref editing, inputEvent.MousePosition, false);
                Press(ref editing, inputEvent.MouseButton);
                break;
            case InputEventType.MouseButtonUp:
                MoveMouse(ref editing, inputEvent.MousePosition, isForUi);
                editing.IsStrokeReleased |= editing.Stroke != MapStroke.None && editing.Stroke == GetStroke(inputEvent.MouseButton);
                break;
            case InputEventType.KeyDown:
            case InputEventType.KeyRepeat:
                TrackModifiers(ref editing, inputEvent.Key, true);
                AskWithKey(ref editing, inputEvent.Key, isForUi);
                break;
            case InputEventType.KeyUp:
                TrackModifiers(ref editing, inputEvent.Key, false);
                break;
        }
    }

    public static bool Edit(
        World world,
        Camera camera,
        in GpuViewport gameArea,
        ReadOnlySpan<Aabb> keptClear)
    {
        ref var map = ref world.Get<Map>();
        ref var editing = ref world.Get<MapEditing>();
        var isChanged = UndoOrRedo(ref editing, ref map);
        if (!editing.IsShown || !editing.IsEditing)
        {
            editing.Stroke = MapStroke.None;
            editing.IsCommandDown = false;
            editing.IsShiftDown = false;
            return isChanged;
        }

        var isStrokeNew = editing.IsStrokeNew;
        if (isStrokeNew)
        {
            editing.FirstCell = GetCellAt(
                editing,
                camera,
                gameArea,
                editing.PressPosition);
            editing.LastCell = editing.FirstCell;
            editing.PressPlace = GetPlaceAt(
                editing,
                camera,
                gameArea,
                editing.PressPosition);
            editing.IsStrokeNew = false;
            editing.History.EndStroke();
        }

        var cell = GetCellAt(
            editing,
            camera,
            gameArea,
            editing.MousePosition);
        if (editing.Tool == MapTool.Entity)
        {
            var pointer = GetPlaceAt(
                editing,
                camera,
                gameArea,
                editing.MousePosition);
            isChanged |= EditEntities(
                ref editing,
                ref map,
                pointer,
                isStrokeNew);
        }
        else if (editing.Stroke == MapStroke.Erase || editing.Tool == MapTool.Tile)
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

    private static bool UndoOrRedo(ref MapEditing editing, ref Map map)
    {
        var isUndone = editing.IsUndoAsked && editing.Stroke == MapStroke.None && editing.History.CanUndo;
        var isRedone = editing.IsRedoAsked && editing.Stroke == MapStroke.None && editing.History.CanRedo;
        editing.IsUndoAsked = false;
        editing.IsRedoAsked = false;
        if (isUndone)
        {
            editing.History.Undo(ref map);
        }
        else if (isRedone)
        {
            editing.History.Redo(ref map);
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

    private static Vector2 GetPlaceAt(
        in MapEditing editing,
        Camera camera,
        in GpuViewport gameArea,
        Vector2 mousePosition)
    {
        var position = camera.GetWorldPosition(mousePosition - gameArea.Position, gameArea.Size);
        return MapPlacing.GetPlaceInTiles(editing, position);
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

    private static void Press(ref MapEditing editing, MouseButton button)
    {
        var stroke = GetStroke(button);
        if (stroke != MapStroke.None && editing.Stroke == MapStroke.None)
        {
            editing.Stroke = stroke;
            editing.PressPosition = editing.MousePosition;
            editing.IsStrokeNew = true;
            editing.IsStrokeReleased = false;
        }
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

    private static void AskWithKey(
        ref MapEditing editing,
        Key key,
        bool isForUi)
    {
        if (!isForUi && key == Key.Z && editing.IsCommandDown && editing.IsShown)
        {
            editing.IsRedoAsked = editing.IsShiftDown;
            editing.IsUndoAsked = !editing.IsShiftDown;
        }
    }
}
