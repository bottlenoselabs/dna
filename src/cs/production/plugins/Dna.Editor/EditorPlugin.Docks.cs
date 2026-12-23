// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int DockCount = (int)UiDock.Bottom + 1;

    private static void CreateDocks()
    {
        State.Docks = ArrayFixed.Create<EditorDock>(Memory.Allocator, DockCount);
        for (var i = 0; i < State.Docks.Capacity; i++)
        {
            var dock = new EditorDock
            {
                ActiveWindow = -1,
                ShownWindow = -1,
                Size = GetFirstDockSize((UiDock)i)
            };
            _ = State.Docks.Add(dock);
        }
    }

    private static float GetFirstDockSize(UiDock dock)
    {
        return dock switch
        {
            UiDock.Left => EditorState.LeftDockWidth,
            UiDock.Right => EditorState.RightDockWidth,
            UiDock.Bottom => EditorState.BottomDockHeight,
            _ => 0
        };
    }

    private static void ShowDocks()
    {
        ShowDock(UiDock.Bottom);
        ShowDock(UiDock.Left);
        ShowDock(UiDock.Right);
    }

    private static void ShowDock(UiDock dock)
    {
        ref var shown = ref State.Docks[(int)dock];
        shown.ShownWindow = -1;
        var shownWindow = IsInDock(shown.ActiveWindow, dock) ? shown.ActiveWindow : FindWindowInDock(dock);
        if (shownWindow < 0)
        {
            return;
        }

        Ui.BeginDock(dock, ref shown.Size);
        for (var i = 0; i < State.Windows.Count; i++)
        {
            if (!IsInDock(i, dock))
            {
                continue;
            }

            ref var window = ref State.Windows[i];
            var previousDock = window.Dock;
            var options = new UiTabOptions
            {
                IsActive = i == shownWindow,
                BadgeCount = GetBadgeCount(i),
                BadgeStatus = UiBadgeStatus.Error
            };
            if (Ui.Tab(
                GetWindowTitle(i),
                ref window.IsOpen,
                ref window.Dock,
                options))
            {
                shown.ActiveWindow = i;
                shownWindow = i;
            }

            ActivateMovedWindow(i, previousDock);
        }

        Ui.EndDock();
        shown.ShownWindow = shownWindow;
    }

    private static int GetBadgeCount(int window)
    {
        return window switch
        {
            EditorState.DiagnosticsWindow => GetErrorCount(),
            EditorState.AssetsWindow => State.FailedAssetCount,
            _ => 0
        };
    }

    private static void ActivateMovedWindow(int index, UiDock previousDock)
    {
        var dock = State.Windows[index].Dock;
        if (dock != previousDock)
        {
            State.Docks[(int)dock].ActiveWindow = index;
        }
    }

    private static bool IsInDock(int index, UiDock dock)
    {
        if (index < 0)
        {
            return false;
        }

        ref readonly var window = ref State.Windows[index];
        return window.Dock == dock && window.IsOpen && window.IsListed;
    }

    private static int FindWindowInDock(UiDock dock)
    {
        for (var i = 0; i < State.Windows.Count; i++)
        {
            if (IsInDock(i, dock))
            {
                return i;
            }
        }

        return -1;
    }
}
