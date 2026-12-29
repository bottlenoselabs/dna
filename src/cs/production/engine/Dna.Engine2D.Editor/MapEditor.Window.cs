// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public static partial class MapEditor
{
    private static readonly Vector4 BrushColor = new(1, 1, 1, 1);
    private static readonly Vector4 BlockedColor = new(1, 0.3f, 0.3f, 1);

    public static void ShowWindow(
        Plugin editor,
        World world,
        [EndsRef] ref MapEditing editing)
    {
        editing.IsEditing = editor.HasInput && !Multiplayer.IsClient;
        editing.IsShown = editor.BeginWindow("Map"u8);
        if (!editing.IsShown)
        {
            return;
        }

        ref var map = ref world.Get<Map>();
        MatchMap(ref map, ref editing);
        EditorUi.TextWrapped(GetHelp(editing));
        ShowTiles(map, ref editing);
        ShowKinds(map, ref editing);
        ShowUndoButtons(ref editing);
        ShowSaveButton(ref map, ref editing);
        map.HasUnsavedEdits = editing.CanSave && editing.History.IsChanged;
        editor.EndWindow();
    }

    public static void AddOverlay(World world, in MapEditing editing)
    {
        if (!editing.IsShown || !editing.IsEditing)
        {
            return;
        }

        if (editing.Tool == MapTool.Entity)
        {
            AddEntitiesOverlay(editing, world.Get<Map>());
            return;
        }

        if (!editing.IsMouseOverGame)
        {
            return;
        }

        var color = editing.IsBlocked ? BlockedColor : BrushColor;
        Span<Vector2> corners = stackalloc Vector2[4];
        if (editing.Stroke == MapStroke.Erase || editing.Tool == MapTool.Tile)
        {
            corners[0] = GetPosition(editing, editing.LastCell.Column, editing.LastCell.Row);
            corners[1] = corners[0] + new Vector2(editing.TileSize, 0);
            corners[2] = corners[0] + new Vector2(editing.TileSize);
            corners[3] = corners[0] + new Vector2(0, editing.TileSize);
            CollisionEditor.AddPolygon(corners, color);
            return;
        }

        var slope = MapPainting.GetSlope(
            world.Get<Map>(),
            editing.FirstCell,
            editing.LastCell,
            editing.Tool == MapTool.SteepSlope);
        if (slope.RowCount == 0)
        {
            return;
        }

        var lowColumn = slope.IsRisingRight ? slope.LowColumn : slope.LowColumn + 1;
        var columnCount = slope.RowCount * slope.ColumnsPerRow;
        var highColumn = slope.IsRisingRight ? lowColumn + columnCount : lowColumn - columnCount;
        corners[0] = GetPosition(editing, lowColumn, slope.BottomRow);
        corners[1] = GetPosition(editing, highColumn, slope.BottomRow);
        corners[2] = GetPosition(editing, highColumn, slope.BottomRow + slope.RowCount);
        CollisionEditor.AddPolygon(corners[..3], color);
    }

    private static StringSpan GetHelp(in MapEditing editing)
    {
        if (Multiplayer.IsClient)
        {
            return "Only the host can change the map."u8;
        }

        if (!editing.IsEditing)
        {
            return "Press the key under Escape to change the map."u8;
        }

        return editing.Tool == MapTool.Entity
            ? "Click in the game to place one, drag one to move it, and right-click to delete it."u8
            : "Drag in the game to paint, and right-drag to erase."u8;
    }

    private static Vector2 GetPosition(
        in MapEditing editing,
        int column,
        int row)
    {
        return editing.BottomLeft + (new Vector2(column, row) * editing.TileSize);
    }

    private static void ShowTiles(in Map map, ref MapEditing editing)
    {
        if (!EditorUi.BeginListBox("Tiles"u8))
        {
            return;
        }

        for (var tile = 1; tile <= map.TileCount; tile++)
        {
            var isWholeTile = map.GetShapeOfTile(tile) is TileShape.None or TileShape.Solid;
            if (!isWholeTile || map.GetSymbol(tile) == 0)
            {
                continue;
            }

            Ui.PushId(tile);
            if (EditorUi.ListBoxRow(map.GetTileName(tile), editing.Tool == MapTool.Tile && editing.Tile == tile))
            {
                editing.Tile = tile;
                editing.Tool = MapTool.Tile;
            }

            Ui.PopId();
        }

        ShowSlope(
            "Steep slope"u8,
            map,
            ref editing,
            MapTool.SteepSlope);
        ShowSlope(
            "Gentle slope"u8,
            map,
            ref editing,
            MapTool.GentleSlope);
        EditorUi.EndListBox();
    }

    private static void ShowSlope(
        StringSpan label,
        in Map map,
        ref MapEditing editing,
        MapTool tool)
    {
        if (MapPainting.HasSlopeTiles(map, tool == MapTool.SteepSlope) && EditorUi.ListBoxRow(label, editing.Tool == tool))
        {
            editing.Tool = tool;
        }
    }

    private static void ShowUndoButtons(ref MapEditing editing)
    {
        var undoOptions = new EditorUiButtonOptions { IsDisabled = !editing.History.CanUndo };
        editing.IsUndoAsked |= EditorUi.Button("Undo"u8, undoOptions);
        EditorUi.SameLine();
        var redoOptions = new EditorUiButtonOptions { IsDisabled = !editing.History.CanRedo };
        editing.IsRedoAsked |= EditorUi.Button("Redo"u8, redoOptions);
        EditorUi.SameLine();
    }

    private static void ShowSaveButton(ref Map map, ref MapEditing editing)
    {
        if (!editing.History.IsChanged)
        {
            editing.SaveError = ErrorCode.None;
        }

        var options = new EditorUiButtonOptions
        {
            Kind = EditorUiButtonKind.Primary,
            IsDisabled = !editing.CanSave || !editing.History.IsChanged
        };
        if (EditorUi.Button("Save map"u8, options))
        {
            KeepSaveResult(MapRawFile.Save(ref map), ref editing);
        }

        EditorUi.Tooltip("Writes the map to its file in assets/raw"u8);
        if (!editing.CanSave)
        {
            EditorUi.Text("This map has no raw file to save to."u8);
        }
        else if (editing.SaveError == ErrorCode.FileChanged)
        {
            ShowSaveOverButton(ref map, ref editing);
        }
        else if (editing.SaveError != ErrorCode.None)
        {
            EditorUi.Text("The map wasn't saved: the log says why."u8);
        }
    }

    private static void ShowSaveOverButton(ref Map map, ref MapEditing editing)
    {
        EditorUi.TextWrapped("The map wasn't saved: its file changed since the game read it."u8);
        var options = new EditorUiButtonOptions { Kind = EditorUiButtonKind.Danger };
        if (EditorUi.Button("Save over it"u8, options))
        {
            KeepSaveResult(MapRawFile.SaveOver(ref map), ref editing);
        }

        EditorUi.Tooltip("Replaces the file's rows and entities with the map's"u8);
    }

    private static void KeepSaveResult(in Result saved, ref MapEditing editing)
    {
        editing.SaveError = saved.IsError ? saved.Error.Code : ErrorCode.None;
        if (saved.IsError)
        {
            Log.Error("{0}"u8, saved.Error);
            return;
        }

        editing.History.SetSaved();
    }
}
