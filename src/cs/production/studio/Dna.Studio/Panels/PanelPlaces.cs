// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics.CodeAnalysis;

namespace bottlenoselabs.Dna.Studio;

internal struct PanelPlaces
{
    private const float SideDockWidth = 320;
    private const float BottomDockHeight = 240;

    public PanelPlace Assistant;
    public PanelPlace Sound;
    public PanelPlace Recordings;
    public PanelPlace Diagnostics;
    public PanelPlace Performance;
    public PanelPlace Memory;
    public PanelPlace Snapshots;
    public PanelPlace Entities;
    public PanelDock Left;
    public PanelDock Right;
    public PanelDock Bottom;

    public static PanelPlaces Create()
    {
        var assistant = new PanelPlace
        {
            Dock = StudioUiDock.Right,
            IsOpen = true
        };
        var sound = new PanelPlace
        {
            Dock = StudioUiDock.Right,
            IsOpen = true
        };
        var recordings = new PanelPlace
        {
            Dock = StudioUiDock.Left,
            IsOpen = true
        };
        var diagnostics = new PanelPlace
        {
            Dock = StudioUiDock.Bottom,
            IsOpen = true
        };
        var performance = new PanelPlace
        {
            Dock = StudioUiDock.Bottom,
            IsOpen = true
        };
        var memory = new PanelPlace
        {
            Dock = StudioUiDock.Bottom,
            IsOpen = true
        };
        var snapshots = new PanelPlace
        {
            Dock = StudioUiDock.Bottom,
            IsOpen = true
        };
        var entities = new PanelPlace
        {
            Dock = StudioUiDock.Left,
            IsOpen = true
        };
        return new PanelPlaces
        {
            Assistant = assistant,
            Sound = sound,
            Recordings = recordings,
            Diagnostics = diagnostics,
            Performance = performance,
            Memory = memory,
            Snapshots = snapshots,
            Entities = entities,
            Left = new PanelDock { Size = SideDockWidth },
            Right = new PanelDock { Size = SideDockWidth },
            Bottom = new PanelDock { Size = BottomDockHeight }
        };
    }

    public void Open(Panel panel)
    {
        ref var place = ref GetPlace(panel);
        place.IsOpen = true;
        if (place.Dock != StudioUiDock.None)
        {
            GetDock(place.Dock).ActivePanel = panel;
        }
    }

    public void ShowDocks(int errorCount)
    {
        ShowDock(StudioUiDock.Bottom, errorCount);
        ShowDock(StudioUiDock.Left, errorCount);
        ShowDock(StudioUiDock.Right, errorCount);
    }

    public bool BeginWindow(Panel panel)
    {
        ref var place = ref GetPlace(panel);
        var previousDock = place.Dock;
        if (previousDock != StudioUiDock.None && GetDock(previousDock).ShownPanel != panel)
        {
            return false;
        }

        var options = new StudioUiWindowOptions
        {
            Size = new Vector2(SideDockWidth, BottomDockHeight),
            IsFollowingEnd = panel == Panel.Assistant
        };
        var isShown = StudioUi.BeginWindow(
            GetTitle(panel),
            ref place.IsOpen,
            ref place.Dock,
            options);
        ActivateMoved(panel, previousDock);
        return isShown;
    }

    public Panel FindShownPanel(StudioUiDock dock)
    {
        var active = GetDock(dock).ActivePanel;
        if (IsInDock(active, dock))
        {
            return active;
        }

        for (var panel = Panel.Assistant; panel <= Panel.Entities; panel++)
        {
            if (IsInDock(panel, dock))
            {
                return panel;
            }
        }

        return Panel.None;
    }

    public readonly bool IsVisible(Panel panel)
    {
        var place = panel switch
        {
            Panel.Assistant => Assistant,
            Panel.Sound => Sound,
            Panel.Recordings => Recordings,
            Panel.Diagnostics => Diagnostics,
            Panel.Performance => Performance,
            Panel.Memory => Memory,
            Panel.Snapshots => Snapshots,
            Panel.Entities => Entities,
            _ => default
        };
        if (!place.IsOpen)
        {
            return false;
        }

        if (place.Dock == StudioUiDock.None)
        {
            return true;
        }

        var dock = place.Dock == StudioUiDock.Left ? Left : place.Dock == StudioUiDock.Right ? Right : Bottom;
        return dock.ShownPanel == panel;
    }

    public static StringSpan GetTitle(Panel panel)
    {
        return panel switch
        {
            Panel.Assistant => "Assistant"u8,
            Panel.Sound => "Sound"u8,
            Panel.Recordings => "Recordings"u8,
            Panel.Performance => "Performance"u8,
            Panel.Memory => "Memory"u8,
            Panel.Snapshots => "Snapshots"u8,
            Panel.Entities => "Entities"u8,
            _ => "Diagnostics"u8
        };
    }

    private void ShowDock(StudioUiDock dock, int errorCount)
    {
        ref var shown = ref GetDock(dock);
        shown.ShownPanel = FindShownPanel(dock);
        if (shown.ShownPanel == Panel.None)
        {
            return;
        }

        StudioUi.BeginDock(dock, ref shown.Size);
        for (var panel = Panel.Assistant; panel <= Panel.Entities; panel++)
        {
            ShowTab(
                panel,
                dock,
                panel == Panel.Diagnostics ? errorCount : 0,
                ref shown);
        }

        StudioUi.EndDock();
    }

    private void ShowTab(
        Panel panel,
        StudioUiDock dock,
        int errorCount,
        ref PanelDock shown)
    {
        if (!IsInDock(panel, dock))
        {
            return;
        }

        ref var place = ref GetPlace(panel);
        var options = new StudioUiTabOptions
        {
            IsActive = shown.ShownPanel == panel,
            BadgeCount = errorCount,
            BadgeStatus = StudioUiBadgeStatus.Error
        };
        if (StudioUi.Tab(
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

    private void ActivateMoved(Panel panel, StudioUiDock previousDock)
    {
        var dock = GetPlace(panel).Dock;
        if (dock != previousDock && dock != StudioUiDock.None)
        {
            GetDock(dock).ActivePanel = panel;
        }
    }

    private bool IsInDock(Panel panel, StudioUiDock dock)
    {
        return panel != Panel.None && GetPlace(panel).IsOpen && GetPlace(panel).Dock == dock;
    }

    [UnscopedRef]
    private ref PanelPlace GetPlace(Panel panel)
    {
        switch (panel)
        {
            case Panel.Assistant:
                return ref Assistant;
            case Panel.Sound:
                return ref Sound;
            case Panel.Recordings:
                return ref Recordings;
            case Panel.Performance:
                return ref Performance;
            case Panel.Memory:
                return ref Memory;
            case Panel.Snapshots:
                return ref Snapshots;
            case Panel.Entities:
                return ref Entities;
            default:
                return ref Diagnostics;
        }
    }

    [UnscopedRef]
    private ref PanelDock GetDock(StudioUiDock dock)
    {
        if (dock == StudioUiDock.Left)
        {
            return ref Left;
        }

        return ref dock == StudioUiDock.Right ? ref Right : ref Bottom;
    }
}
