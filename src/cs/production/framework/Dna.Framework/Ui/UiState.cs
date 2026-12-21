// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal struct UiState
{
    public GpuHeap Heap;
    public GpuRenderPipeline Pipeline;
    public ArrayFixed<UiRectangle> Clips;
    public ArrayFixed<UiQuad> Quads;
    public ArrayFixed<UiQuadRun> QuadRuns;
    public Vector2 ScreenSize;
    public float Scale;
    public long FrameCount;
    public bool IsFullLogged;
    public bool ConvertsToLinear;
    public Vector2 MousePixels;
    public Vector2 MousePosition;
    public Vector2 MouseMovement;
    public bool IsMouseDown;
    public bool IsPressedSoon;
    public bool IsReleasedSoon;
    public bool IsPressed;
    public bool IsReleased;
    public bool IsRightPressedSoon;
    public bool IsRightPressed;
    public TimeSpan Time;
    public TimeSpan LastPressTime;
    public Vector2 LastPressPixels;
    public bool IsFirstOfTwoPressed;
    public bool IsDoublePressedSoon;
    public bool IsDoublePressed;
    public float WheelSoon;
    public float Wheel;
    public uint HeldId;
    public UiHover Hover;
    public Key FocusKey;
    public uint FocusedId;
    public UiNeighbors Focusable;
    public bool IsFocusMovedSoon;
    public bool IsFocusMoved;
    public UiKeys KeysSoon;
    public uint ContextMenuKeyIdSoon;
    public uint ContextMenuKeyId;
    public UiKeys Keys;
    public bool IsLeftShiftDown;
    public bool IsRightShiftDown;
    public ArrayFixed<uint> Ids;
    public ArrayFixed<UiWindow> Windows;
    public int WindowIndex;
    public int OuterWindowIndex;
    public int TopOrder;
    public uint WindowUnderMouseId;
    public uint OpenPopupId;
    public uint HighlightedId;
    public UiNeighbors Options;
    public bool IsHighlightedChosen;
    public bool IsScrollingToHighlighted;
    public UiNeighbors MenuTitles;
    public uint MenuToOpenId;
    public bool IsMenuOpen;
    public bool IsInMenu;
    public bool IsMenuCheckable;
    public float MenuLabelsWidth;
    public UiRectangle ContextMenuAnchor;
    public HashMapFixed<uint, Vector2, HashKey<uint>> WidgetStates;
    public StringFixed Text;
    public UiTable Table;
    public ArrayFixed<UiTableColumn> TableColumns;
    public StringFixed TableLabels;
    public ArrayFixed<UiPanel> Panels;
    public UiLayout WindowLayout;
    public UiLayout PopupLayout;
    public UiFontState Font;
    public UiIconAtlasState Icons;
    public GpuSampler AtlasSampler;
}
