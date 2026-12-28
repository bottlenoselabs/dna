// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    internal const int DockCount = (int)EditorUiDock.Bottom + 1;

    private static void CreateDocks()
    {
        for (var i = 0; i < DockCount; i++)
        {
            var dock = new EditorDock
            {
                ActiveWindow = -1,
                ShownWindow = -1,
                Size = GetFirstDockSize((EditorUiDock)i)
            };
            State.Docks[i] = dock;
        }
    }

    private static float GetFirstDockSize(EditorUiDock dock)
    {
        return dock switch
        {
            EditorUiDock.Left => EditorState.LeftDockWidth,
            EditorUiDock.Right => EditorState.RightDockWidth,
            EditorUiDock.Bottom => EditorState.BottomDockHeight,
            _ => 0
        };
    }

    private static void ShowDocks()
    {
        ShowDock(EditorUiDock.Bottom);
        ShowDock(EditorUiDock.Left);
        ShowDock(EditorUiDock.Right);
    }

    private static void ShowDock(EditorUiDock dock)
    {
        ref var shown = ref State.Docks[(int)dock];
        shown.ShownWindow = -1;
        var shownWindow = IsInDock(shown.ActiveWindow, dock) ? shown.ActiveWindow : FindWindowInDock(dock);
        if (shownWindow < 0)
        {
            return;
        }

        EditorUi.BeginDock(dock, ref shown.Size);
        for (var i = 0; i < State.Windows.Count; i++)
        {
            if (!IsInDock(i, dock))
            {
                continue;
            }

            ref var window = ref State.Windows[i];
            var previousDock = window.Dock;
            var options = new EditorUiTabOptions
            {
                IsActive = i == shownWindow,
                BadgeCount = GetBadgeCount(i),
                BadgeStatus = EditorUiBadgeStatus.Error
            };
            if (EditorUi.Tab(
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

        EditorUi.EndDock();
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

    private static void ActivateMovedWindow(int index, EditorUiDock previousDock)
    {
        var dock = State.Windows[index].Dock;
        if (dock != previousDock)
        {
            State.Docks[(int)dock].ActiveWindow = index;
        }
    }

    private static bool IsInDock(int index, EditorUiDock dock)
    {
        if (index < 0)
        {
            return false;
        }

        ref readonly var window = ref State.Windows[index];
        return window.Dock == dock && window.IsOpen && window.IsListed;
    }

    private static int FindWindowInDock(EditorUiDock dock)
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
