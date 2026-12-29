// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal struct PanelPlace
{
    private const float SideDockWidth = 320;
    private const float BottomDockHeight = 240;

    public EditorUiDock Dock;
    public float DockSize;
    public bool IsOpen;

    public static PanelPlace Create()
    {
        return new PanelPlace
        {
            Dock = EditorUiDock.Right,
            DockSize = SideDockWidth,
            IsOpen = true
        };
    }

    public void ShowDock(ReadOnlySpan<byte> title)
    {
        if (!IsOpen || Dock == EditorUiDock.None)
        {
            return;
        }

        var previousDock = Dock;
        var tabOptions = new EditorUiTabOptions { IsActive = true };
        EditorUi.BeginDock(Dock, ref DockSize);
        _ = EditorUi.Tab(
            title,
            ref IsOpen,
            ref Dock,
            tabOptions);
        EditorUi.EndDock();
        ResizeWhenMoved(previousDock);
    }

    public bool BeginWindow(ReadOnlySpan<byte> title)
    {
        var previousDock = Dock;
        var windowOptions = new EditorUiWindowOptions { Size = new Vector2(SideDockWidth, BottomDockHeight) };
        var isShown = EditorUi.BeginWindow(
            title,
            ref IsOpen,
            ref Dock,
            windowOptions);
        ResizeWhenMoved(previousDock);
        return isShown;
    }

    private void ResizeWhenMoved(EditorUiDock previousDock)
    {
        if (Dock != previousDock)
        {
            DockSize = Dock == EditorUiDock.Bottom ? BottomDockHeight : SideDockWidth;
        }
    }
}
