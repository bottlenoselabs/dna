// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    internal const int DockCount = (int)StudioUiDock.Bottom + 1;

    private static void CreateDocks()
    {
        for (var i = 0; i < DockCount; i++)
        {
            var dock = new EditorDock
            {
                ActiveWindow = -1,
                ShownWindow = -1,
                Size = GetFirstDockSize((StudioUiDock)i)
            };
            State.Docks[i] = dock;
        }
    }

    private static float GetFirstDockSize(StudioUiDock dock)
    {
        return dock switch
        {
            StudioUiDock.Left => EditorState.LeftDockWidth,
            StudioUiDock.Right => EditorState.RightDockWidth,
            StudioUiDock.Bottom => EditorState.BottomDockHeight,
            _ => 0
        };
    }

    private static void ShowDocks()
    {
        ShowDock(StudioUiDock.Bottom);
        ShowDock(StudioUiDock.Left);
        ShowDock(StudioUiDock.Right);
    }

    private static void ShowDock(StudioUiDock dock)
    {
        ref var shown = ref State.Docks[(int)dock];
        shown.ShownWindow = -1;
        var shownWindow = IsInDock(shown.ActiveWindow, dock) ? shown.ActiveWindow : FindWindowInDock(dock);
        if (shownWindow < 0)
        {
            return;
        }

        StudioUi.BeginDock(dock, ref shown.Size);
        for (var i = 0; i < State.Windows.Count; i++)
        {
            if (!IsInDock(i, dock))
            {
                continue;
            }

            ref var window = ref State.Windows[i];
            var previousDock = window.Dock;
            var options = new StudioUiTabOptions
            {
                IsActive = i == shownWindow,
                BadgeCount = GetBadgeCount(i),
                BadgeStatus = StudioUiBadgeStatus.Error
            };
            if (StudioUi.Tab(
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

        StudioUi.EndDock();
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

    private static void ActivateMovedWindow(int index, StudioUiDock previousDock)
    {
        var dock = State.Windows[index].Dock;
        if (dock != previousDock)
        {
            State.Docks[(int)dock].ActiveWindow = index;
        }
    }

    private static bool IsInDock(int index, StudioUiDock dock)
    {
        if (index < 0)
        {
            return false;
        }

        ref readonly var window = ref State.Windows[index];
        return window.Dock == dock && window.IsOpen && window.IsListed;
    }

    private static int FindWindowInDock(StudioUiDock dock)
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
