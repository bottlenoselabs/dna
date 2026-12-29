// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

internal partial struct EditorUiState : IPluginState
{
    public StringBounded Text;
    public ArrayBoundedInline<EditorUiWindow, EditorUiWindows> Windows;
    public long FrameCount;
    public int WindowIndex;
    public bool IsReadOnly;
    public int OuterWindowIndex;
    public EditorUiLayout WindowLayout;
    public EditorUiLayout PopupLayout;
    public EditorUiHover Hover;
    public uint PickedColorId;
    public Vector3 PickedColor;
    public uint SelectionId;
    public int SelectionAnchor;
    public bool IsWordSelected;
    public uint NumberTextId;
    public bool IsNumberTextShown;
    public StringBounded NumberText;
    public StringBounded ShownText;
    public float ScrubbedValue;
    public uint AutocompleteId;
    public StringBounded AutocompleteText;
    public int SuggestionCount;
    public EditorUiDockSizes DockSizes;
    public EditorUiDockSizes LastDockSizes;
    public EditorUiDockBodies DockBodies;
    public float DockGrabOffset;
    public uint MovedWindowId;
    public uint DroppedWindowId;
    public Vector2 DropPosition;
    public EditorUiTabs Tabs;
    public uint TabToChooseId;
    public uint OpenPopupId;
    public uint PopoverId;
    public bool IsInPopover;
    public uint HighlightedId;
    public UiNeighbors Options;
    public bool IsHighlightedChosen;
    public bool IsScrollingToHighlighted;
    public UiNeighbors MenuTitles;
    public uint MenuToOpenId;
    public bool IsMenuOpen;
    public bool IsInMenu;
    public bool IsInToolbarLeading;
    public bool IsMenuCheckable;
    public float MenuLabelsWidth;
    public UiRectangle ContextMenuAnchor;
    public EditorUiListBox ListBox;
    public UiNeighbors ListBoxSelected;
    public uint WheelListBoxIdSoon;
    public uint WheelListBoxId;
    public EditorUiTimeline Timeline;
    public bool IsDialogNew;
    public int DialogButtonCount;
    public bool HasDialogDangerButton;
    public bool HasDialogPrimaryButton;
    public float DialogContentWidth;
    public float DialogButtonsWidth;
    public float LastDialogButtonsWidth;
    public EditorUiTable Table;
    public ArrayBoundedInline<EditorUiTableColumn, EditorUiTableColumns> TableColumns;
    public StringBounded TableLabels;
    public ArrayBoundedInline<EditorUiPanel, EditorUiPanels> Panels;
}
