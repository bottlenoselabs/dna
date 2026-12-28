// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct GameUiScreen
{
    public uint Id;
    public long LastFrame;
    public float UiScale;
    public Vector2 UiMousePosition;
    public Vector2 Size;
    public Vector2 Margin;
    public float Top;
    public UiRectangle List;
    public int ListQuad;
    public int RowCount;
    public int FocusedRow;
    public uint HoveredId;
    public uint DraggedId;
    public bool IsMenuOpen;
    public bool AreTabsOpen;
    public bool HasTabs;
    public float TabLeft;
    public UiNeighbors Tabs;
    public uint ActiveTabId;
    public uint TabToChooseId;
    public uint ListId;
    public uint FocusedRowId;
    public uint LastFocusedRowId;
    public TimeSpan FocusTime;
    public bool IsDimLight;
    public float DimFrom;
    public float DimTo;
    public TimeSpan DimTime;
    public bool IsFocusedRowChangeable;
    public StringFixed Hint;
    public uint DialogId;
    public long DialogFrame;
    public bool IsConfirmFocused;
    public TimeSpan DialogFocusTime;
}
