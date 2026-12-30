// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

internal partial struct StudioUiState : IPluginState
{
    public StringBounded Text;
    public ArrayBoundedInline<StudioUiWindow, StudioUiWindows> Windows;
    public long FrameCount;
    public int WindowIndex;
    public bool IsReadOnly;
    public int OuterWindowIndex;
    public StudioUiLayout WindowLayout;
    public StudioUiLayout PopupLayout;
    public StudioUiHover Hover;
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
    public StudioUiDockSizes DockSizes;
    public StudioUiDockSizes LastDockSizes;
    public StudioUiDockBodies DockBodies;
    public float DockGrabOffset;
    public uint MovedWindowId;
    public uint DroppedWindowId;
    public Vector2 DropPosition;
    public StudioUiTabs Tabs;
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
    public StudioUiListBox ListBox;
    public UiNeighbors ListBoxSelected;
    public uint WheelListBoxIdSoon;
    public uint WheelListBoxId;
    public StudioUiTimeline Timeline;
    public bool IsDialogNew;
    public int DialogButtonCount;
    public bool HasDialogDangerButton;
    public bool HasDialogPrimaryButton;
    public float DialogContentWidth;
    public float DialogButtonsWidth;
    public float LastDialogButtonsWidth;
    public StudioUiTable Table;
    public ArrayBoundedInline<StudioUiTableColumn, StudioUiTableColumns> TableColumns;
    public StringBounded TableLabels;
    public ArrayBoundedInline<StudioUiPanel, StudioUiPanels> Panels;
}
