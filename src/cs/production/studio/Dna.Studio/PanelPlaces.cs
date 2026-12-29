// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

internal struct PanelPlaces
{
    private const float SideDockWidth = 320;
    private const float BottomDockHeight = 240;

    public PanelPlace Sound;
    public PanelPlace Recordings;
    public PanelDock Left;
    public PanelDock Right;
    public PanelDock Bottom;

    public static PanelPlaces Create()
    {
        var sound = new PanelPlace
        {
            Dock = EditorUiDock.Right,
            IsOpen = true
        };
        var recordings = new PanelPlace
        {
            Dock = EditorUiDock.Left,
            IsOpen = true
        };
        return new PanelPlaces
        {
            Sound = sound,
            Recordings = recordings,
            Left = new PanelDock { Size = SideDockWidth },
            Right = new PanelDock { Size = SideDockWidth },
            Bottom = new PanelDock { Size = BottomDockHeight }
        };
    }

    public void Open(Panel panel)
    {
        ref var place = ref GetPlace(panel);
        place.IsOpen = true;
        if (place.Dock != EditorUiDock.None)
        {
            GetDock(place.Dock).ActivePanel = panel;
        }
    }

    public void ShowDocks()
    {
        ShowDock(EditorUiDock.Bottom);
        ShowDock(EditorUiDock.Left);
        ShowDock(EditorUiDock.Right);
    }

    public bool BeginWindow(Panel panel)
    {
        ref var place = ref GetPlace(panel);
        var previousDock = place.Dock;
        if (previousDock != EditorUiDock.None && GetDock(previousDock).ShownPanel != panel)
        {
            return false;
        }

        var options = new EditorUiWindowOptions { Size = new Vector2(SideDockWidth, BottomDockHeight) };
        var isShown = EditorUi.BeginWindow(
            GetTitle(panel),
            ref place.IsOpen,
            ref place.Dock,
            options);
        ActivateMoved(panel, previousDock);
        return isShown;
    }

    public Panel FindShownPanel(EditorUiDock dock)
    {
        var active = GetDock(dock).ActivePanel;
        if (IsInDock(active, dock))
        {
            return active;
        }

        if (IsInDock(Panel.Sound, dock))
        {
            return Panel.Sound;
        }

        return IsInDock(Panel.Recordings, dock) ? Panel.Recordings : Panel.None;
    }

    public static StringSpan GetTitle(Panel panel)
    {
        return panel == Panel.Sound ? "Sound"u8 : "Recordings"u8;
    }

    private void ShowDock(EditorUiDock dock)
    {
        ref var shown = ref GetDock(dock);
        shown.ShownPanel = FindShownPanel(dock);
        if (shown.ShownPanel == Panel.None)
        {
            return;
        }

        EditorUi.BeginDock(dock, ref shown.Size);
        ShowTab(Panel.Sound, dock, ref shown);
        ShowTab(Panel.Recordings, dock, ref shown);
        EditorUi.EndDock();
    }

    private void ShowTab(
        Panel panel,
        EditorUiDock dock,
        ref PanelDock shown)
    {
        if (!IsInDock(panel, dock))
        {
            return;
        }

        ref var place = ref GetPlace(panel);
        var options = new EditorUiTabOptions { IsActive = shown.ShownPanel == panel };
        if (EditorUi.Tab(
            GetTitle(panel),
            ref place.IsOpen,
            ref place.Dock,
            options))
        {
            shown.ActivePanel = panel;
            shown.ShownPanel = panel;
        }

        ActivateMoved(panel, dock);
    }

    private void ActivateMoved(Panel panel, EditorUiDock previousDock)
    {
        var dock = GetPlace(panel).Dock;
        if (dock != previousDock && dock != EditorUiDock.None)
        {
            GetDock(dock).ActivePanel = panel;
        }
    }

    private bool IsInDock(Panel panel, EditorUiDock dock)
    {
        return panel != Panel.None && GetPlace(panel).IsOpen && GetPlace(panel).Dock == dock;
    }

    [UnscopedRef]
    private ref PanelPlace GetPlace(Panel panel)
    {
        return ref panel == Panel.Sound ? ref Sound : ref Recordings;
    }

    [UnscopedRef]
    private ref PanelDock GetDock(EditorUiDock dock)
    {
        if (dock == EditorUiDock.Left)
        {
            return ref Left;
        }

        return ref dock == EditorUiDock.Right ? ref Right : ref Bottom;
    }
}
