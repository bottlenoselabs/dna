// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    internal const int MaximumGameWindowCount = 16;

    private const float SmallestVisibleSize = 100;

    public static bool BeginWindow(StringSpan title)
    {
        var index = FindOrAddGameWindow(title);
        if (index < 0)
        {
            return false;
        }

        State.Windows[index].IsBegun = true;
        State.Windows[index].IsUsed = true;
        if (!State.IsShown || !BeginWindow(index))
        {
            return false;
        }

        StudioUi.IsReadOnly = Multiplayer.IsClient;
        return true;
    }

    public static void EndWindow()
    {
        StudioUi.EndWindow();
    }

    private static void CreateWindows()
    {
        for (var i = 0; i < EditorState.WindowCount; i++)
        {
            _ = State.Windows.Add(default);
            ResetWindow(i);
        }
    }

    private static StringSpan GetWindowTitle(int index)
    {
        return index switch
        {
            EditorState.EntitiesWindow => "Entities"u8,
            EditorState.MemoryWindow => "Memory"u8,
            EditorState.PerformanceWindow => "Performance"u8,
            EditorState.DiagnosticsWindow => "Diagnostics"u8,
            EditorState.ConsoleWindow => "Console"u8,
            EditorState.AssetsWindow => "Assets"u8,
            EditorState.UiSettingsWindow => "Ui Settings"u8,
            _ => State.Windows[index].Title
        };
    }

    private static bool BeginWindow(int index)
    {
        ref var window = ref State.Windows[index];
        if (window.Dock != StudioUiDock.None && State.Docks[(int)window.Dock].ShownWindow != index)
        {
            return false;
        }

        var options = new StudioUiWindowOptions
        {
            Position = Vector2.Min(window.Position, Ui.Size - new Vector2(SmallestVisibleSize))
        };
        var previousDock = window.Dock;
        var isShown = StudioUi.BeginWindow(
            GetWindowTitle(index),
            ref window.IsOpen,
            ref window.Dock,
            options);
        if (window.Dock == StudioUiDock.None)
        {
            window.Position = StudioUi.GetWindowPosition(GetWindowTitle(index));
        }

        ActivateMovedWindow(index, previousDock);
        return isShown;
    }

    private static void ShowWindows()
    {
        if (BeginWindow(EditorState.EntitiesWindow))
        {
            ShowEntities();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.MemoryWindow))
        {
            ShowMemory();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.PerformanceWindow))
        {
            ShowPerformance();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.DiagnosticsWindow))
        {
            ShowDiagnostics();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.ConsoleWindow))
        {
            ShowConsole();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.AssetsWindow))
        {
            ShowAssets();
            StudioUi.EndWindow();
        }

        if (BeginWindow(EditorState.UiSettingsWindow))
        {
            ShowUiSettings();
            StudioUi.EndWindow();
        }
    }

    private static void ListWindows()
    {
        for (var i = 0; i < State.Windows.Count; i++)
        {
            ref var window = ref State.Windows[i];
            window.IsListed = i < EditorState.WindowCount || window.IsBegun;
            window.IsBegun = false;
        }
    }

    private static void ShowWindowMenu()
    {
        if (!StudioUi.BeginMenu("Window"u8))
        {
            return;
        }

        ShowWindowItem(EditorState.EntitiesWindow, false);
        ShowWindowItem(EditorState.MemoryWindow, false);
        ShowWindowItem(EditorState.PerformanceWindow, !Profiler.IsEnabled);
        ShowWindowItem(EditorState.DiagnosticsWindow, false);
        ShowWindowItem(EditorState.ConsoleWindow, false);
        ShowWindowItem(EditorState.AssetsWindow, false);
        ShowWindowItem(EditorState.UiSettingsWindow, false);
        ShowGameWindowItems();
        StudioUi.Separator();
        if (StudioUi.MenuItem("Reset Layout"u8))
        {
            ResetLayout();
        }

        StudioUi.EndMenu();
    }

    private static void ShowGameWindowItems()
    {
        var isFirst = true;
        for (var i = EditorState.WindowCount; i < State.Windows.Count; i++)
        {
            if (!State.Windows[i].IsListed)
            {
                continue;
            }

            if (isFirst)
            {
                StudioUi.Separator();
                isFirst = false;
            }

            ShowWindowItem(i, false);
        }
    }

    private static void ShowWindowItem(int index, bool isDisabled)
    {
        ref var window = ref State.Windows[index];
        var options = new StudioUiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = window.IsOpen,
            IsDisabled = isDisabled
        };
        if (!StudioUi.MenuItem(GetWindowTitle(index), options))
        {
            return;
        }

        if (window.IsOpen)
        {
            window.IsOpen = false;
            return;
        }

        OpenWindow(index);
    }

    private static void OpenWindow(int index)
    {
        ref var window = ref State.Windows[index];
        window.IsOpen = true;
        State.Docks[(int)window.Dock].ActiveWindow = index;
    }

    private static int FindOrAddGameWindow(StringSpan title)
    {
        var index = FindWindow(title, EditorState.WindowCount);
        if (index >= 0)
        {
            return index;
        }

        if (State.Windows.Count < State.Windows.Capacity)
        {
            return AddWindow(title) ? State.Windows.Count - 1 : -1;
        }

        index = FindUnusedWindow();
        if (index < 0)
        {
            Checks.Fail("The in-game editor has {0} of the game's windows, as many as it can hold."u8, MaximumGameWindowCount);
            return -1;
        }

        if (!TryCreateTitle(title, out var createdTitle))
        {
            return -1;
        }

        State.Windows[index].Title.Destroy();
        State.Windows[index].Title = createdTitle;
        ResetWindow(index);
        return index;
    }

    private static int FindWindow(StringSpan title, int first)
    {
        for (var i = first; i < State.Windows.Count; i++)
        {
            if (GetWindowTitle(i) == title)
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindUnusedWindow()
    {
        for (var i = EditorState.WindowCount; i < State.Windows.Count; i++)
        {
            if (!State.Windows[i].IsUsed)
            {
                return i;
            }
        }

        return -1;
    }

    private static bool AddWindow(StringSpan title)
    {
        if (!TryCreateTitle(title, out var createdTitle))
        {
            return false;
        }

        _ = State.Windows.Add(new EditorWindow { Title = createdTitle });
        ResetWindow(State.Windows.Count - 1);
        return true;
    }

    private static bool TryCreateTitle(StringSpan title, out StringBounded created)
    {
        created = StringBounded.Create(Memory.Allocator, title.Length);
        return created.IsAlive && created.Append(title);
    }

    private static void ResetWindow(int index)
    {
        ref var window = ref State.Windows[index];
        window.Position = Vector2.Zero;
        window.Dock = GetFirstDock(index);
        window.IsOpen = IsOpenAtFirst(index);
    }

    private static StudioUiDock GetFirstDock(int index)
    {
        return index switch
        {
            EditorState.EntitiesWindow => StudioUiDock.Left,
            EditorState.MemoryWindow or EditorState.PerformanceWindow or EditorState.DiagnosticsWindow or EditorState.ConsoleWindow or EditorState.AssetsWindow => StudioUiDock.Bottom,
            _ => StudioUiDock.Right
        };
    }

    private static bool IsOpenAtFirst(int index)
    {
        return index == EditorState.EntitiesWindow;
    }

    private static void DestroyWindows()
    {
        for (var i = 0; i < State.Windows.Count; i++)
        {
            State.Windows[i].Title.Destroy();
        }

        State.Windows = default;
    }
}
