// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumGameWindowCount = 16;
    private const float SmallestVisibleSize = 100;

    public static bool BeginWindow(ReadOnlySpan<byte> title)
    {
        if (!State.Windows.IsAlive)
        {
            return false;
        }

        var index = FindOrAddGameWindow(title);
        if (index < 0)
        {
            return false;
        }

        State.Windows[index].IsBegun = true;
        State.Windows[index].IsUsed = true;
        return State.IsShown && BeginWindow(index);
    }

    public static void EndWindow()
    {
        Ui.EndWindow();
    }

    private static bool CreateWindows()
    {
        State.Windows = ArrayBounded.Create<EditorWindow>(Memory.Allocator, EditorState.WindowCount + MaximumGameWindowCount);
        for (var i = 0; i < EditorState.WindowCount && State.Windows.IsAlive; i++)
        {
            _ = State.Windows.Add(default);
            ResetWindow(i);
        }

        return State.Windows.IsAlive;
    }

    private static ReadOnlySpan<byte> GetWindowTitle(int index)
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
            _ => State.Windows[index].Title.AsUtf8()
        };
    }

    private static bool BeginWindow(int index)
    {
        ref var window = ref State.Windows[index];
        if (window.Dock != UiDock.None && State.Docks[(int)window.Dock].ShownWindow != index)
        {
            return false;
        }

        var options = new UiWindowOptions
        {
            Position = Vector2.Min(window.Position, Ui.Size - new Vector2(SmallestVisibleSize))
        };
        var previousDock = window.Dock;
        var isShown = Ui.BeginWindow(
            GetWindowTitle(index),
            ref window.IsOpen,
            ref window.Dock,
            options);
        if (window.Dock == UiDock.None)
        {
            window.Position = Ui.GetWindowPosition(GetWindowTitle(index));
        }

        ActivateMovedWindow(index, previousDock);
        return isShown;
    }

    private static void ShowWindows()
    {
        if (BeginWindow(EditorState.EntitiesWindow))
        {
            ShowEntities();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.MemoryWindow))
        {
            ShowMemory();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.PerformanceWindow))
        {
            ShowPerformance();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.DiagnosticsWindow))
        {
            ShowDiagnostics();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.ConsoleWindow))
        {
            ShowConsole();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.AssetsWindow))
        {
            ShowAssets();
            Ui.EndWindow();
        }

        if (BeginWindow(EditorState.UiSettingsWindow))
        {
            ShowUiSettings();
            Ui.EndWindow();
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
        if (!Ui.BeginMenu("Window"u8))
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
        Ui.Separator();
        if (Ui.MenuItem("Reset Layout"u8))
        {
            ResetLayout();
        }

        Ui.EndMenu();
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
                Ui.Separator();
                isFirst = false;
            }

            ShowWindowItem(i, false);
        }
    }

    private static void ShowWindowItem(int index, bool isDisabled)
    {
        ref var window = ref State.Windows[index];
        var options = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = window.IsOpen,
            IsDisabled = isDisabled
        };
        if (!Ui.MenuItem(GetWindowTitle(index), options))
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

    private static int FindOrAddGameWindow(ReadOnlySpan<byte> title)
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

    private static int FindWindow(ReadOnlySpan<byte> title, int first)
    {
        for (var i = first; i < State.Windows.Count; i++)
        {
            if (GetWindowTitle(i).SequenceEqual(title))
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

    private static bool AddWindow(ReadOnlySpan<byte> title)
    {
        if (!TryCreateTitle(title, out var createdTitle))
        {
            return false;
        }

        _ = State.Windows.Add(new EditorWindow { Title = createdTitle });
        ResetWindow(State.Windows.Count - 1);
        return true;
    }

    private static bool TryCreateTitle(ReadOnlySpan<byte> title, out StringFixed created)
    {
        created = StringFixed.Create(Memory.Allocator, title.Length);
        return created.IsAlive && created.Append(title);
    }

    private static void ResetWindow(int index)
    {
        ref var window = ref State.Windows[index];
        window.Position = Vector2.Zero;
        window.Dock = GetFirstDock(index);
        window.IsOpen = IsOpenAtFirst(index);
    }

    private static UiDock GetFirstDock(int index)
    {
        return index switch
        {
            EditorState.EntitiesWindow => UiDock.Left,
            EditorState.MemoryWindow or EditorState.PerformanceWindow or EditorState.DiagnosticsWindow or EditorState.ConsoleWindow or EditorState.AssetsWindow => UiDock.Bottom,
            _ => UiDock.Right
        };
    }

    private static bool IsOpenAtFirst(int index)
    {
        return index == EditorState.EntitiesWindow;
    }

    private static void DestroyWindows()
    {
        if (State.Windows.IsAlive)
        {
            for (var i = 0; i < State.Windows.Count; i++)
            {
                State.Windows[i].Title.Destroy();
            }
        }

        State.Windows.Destroy();
        State.Windows = default;
        State.Docks.Destroy();
        State.Docks = default;
    }
}
