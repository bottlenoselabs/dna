// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Engine2D;

internal struct MapEditing
{
    public MapHistory History;
    public Vector2 BottomLeft;
    public float TileSize;
    public int CookedCount;
    public MapTool Tool;
    public int Tile;
    public MapStroke Stroke;
    public Vector2 PressPosition;
    public Vector2 MousePosition;
    public MapCell FirstCell;
    public MapCell LastCell;
    public bool IsStrokeNew;
    public bool IsStrokeReleased;
    public bool IsMouseOverGame;
    public bool IsBlocked;
    public bool IsShown;
    public bool IsPainting;
    public bool IsCommandDown;
    public bool IsShiftDown;
    public bool IsUndoAsked;
    public bool IsRedoAsked;
    public bool CanSave;
    public bool HasSaveFailed;
}
