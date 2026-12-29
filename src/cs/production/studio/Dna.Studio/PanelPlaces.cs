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
    public PanelPlace Diagnostics;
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
        var diagnostics = new PanelPlace
        {
            Dock = EditorUiDock.Bottom,
            IsOpen = true
        };
        return new PanelPlaces
        {
            Sound = sound,
            Recordings = recordings,
            Diagnostics = diagnostics,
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

    public void ShowDocks(int errorCount)
    {
        ShowDock(EditorUiDock.Bottom, errorCount);
        ShowDock(EditorUiDock.Left, errorCount);
        ShowDock(EditorUiDock.Right, errorCount);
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

        for (var panel = Panel.Sound; panel <= Panel.Diagnostics; panel++)
        {
            if (IsInDock(panel, dock))
            {
                return panel;
            }
        }

        return Panel.None;
    }

    public static StringSpan GetTitle(Panel panel)
    {
        return panel switch
        {
            Panel.Sound => "Sound"u8,
            Panel.Recordings => "Recordings"u8,
            _ => "Diagnostics"u8
        };
    }

    private void ShowDock(EditorUiDock dock, int errorCount)
    {
        ref var shown = ref GetDock(dock);
        shown.ShownPanel = FindShownPanel(dock);
        if (shown.ShownPanel == Panel.None)
        {
            return;
        }

        EditorUi.BeginDock(dock, ref shown.Size);
        for (var panel = Panel.Sound; panel <= Panel.Diagnostics; panel++)
        {
            ShowTab(
                panel,
                dock,
                panel == Panel.Diagnostics ? errorCount : 0,
                ref shown);
        }

        EditorUi.EndDock();
    }

    private void ShowTab(
        Panel panel,
        EditorUiDock dock,
        int errorCount,
        ref PanelDock shown)
    {
        if (!IsInDock(panel, dock))
        {
            return;
        }

        ref var place = ref GetPlace(panel);
        var options = new EditorUiTabOptions
        {
            IsActive = shown.ShownPanel == panel,
            BadgeCount = errorCount,
            BadgeStatus = EditorUiBadgeStatus.Error
        };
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
        if (panel == Panel.Diagnostics)
        {
            return ref Diagnostics;
        }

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
