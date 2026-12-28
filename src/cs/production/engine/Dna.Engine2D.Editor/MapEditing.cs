// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D.Editor;

[PublicAPI]
public struct MapEditing
{
    internal MapHistory History;
    internal ArrayBounded<MapKind> Kinds;
    internal Vector2 BottomLeft;
    internal float TileSize;
    internal int ReloadCount;
    internal MapTool Tool;
    internal int Tile;
    internal int Kind;
    internal int HeldKind;
    internal int HeldIndex;
    internal Vector2 HeldPlace;
    internal Vector2 PressPlace;
    internal bool IsHeldNew;
    internal MapStroke Stroke;
    internal Vector2 PressPosition;
    internal Vector2 MousePosition;
    internal MapCell FirstCell;
    internal MapCell LastCell;
    internal bool IsStrokeNew;
    internal bool IsStrokeReleased;
    internal bool IsMouseOverGame;
    internal bool IsBlocked;
    internal bool IsShown;
    internal bool IsEditing;
    internal bool IsCommandDown;
    internal bool IsShiftDown;
    internal bool IsUndoAsked;
    internal bool IsRedoAsked;
    internal bool CanSave;
    internal ErrorCode SaveError;
}
