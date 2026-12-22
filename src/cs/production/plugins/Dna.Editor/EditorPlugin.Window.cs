// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int EntitiesWindow = 0;
    private const int MemoryWindow = 1;
    private const int PerformanceWindow = 2;
    private const int DiagnosticsWindow = 3;
    private const int ConsoleWindow = 4;
    private const int AssetsWindow = 5;
    private const int UiSettingsWindow = 6;
    private const int EditorWindowCount = 7;
    private const int MaximumGameWindowCount = 16;
    private const float SmallestVisibleSize = 100;

    private static ArrayFixed<EditorWindow> _windows;

    public static bool BeginWindow(ReadOnlySpan<byte> title)
    {
        if (!_windows.IsAlive)
        {
            return false;
        }

        var index = FindOrAddGameWindow(title);
        if (index < 0)
        {
            return false;
        }

        _windows[index].IsBegun = true;
        _windows[index].IsUsed = true;
        return _isShown && BeginWindow(index);
    }

    public static void EndWindow()
    {
        Ui.EndWindow();
    }

    private static bool CreateWindows()
    {
        _windows = ArrayFixed.Create<EditorWindow>(Memory.Allocator, EditorWindowCount + MaximumGameWindowCount);
        return _windows.IsAlive &&
            AddWindow("Entities"u8) &&
            AddWindow("Memory"u8) &&
            AddWindow("Performance"u8) &&
            AddWindow("Diagnostics"u8) &&
            AddWindow("Console"u8) &&
            AddWindow("Assets"u8) &&
            AddWindow("Ui Settings"u8);
    }

    private static bool BeginWindow(int index)
    {
        ref var window = ref _windows[index];
        if (window.Dock != UiDock.None && _docks[(int)window.Dock].ShownWindow != index)
        {
            return false;
        }

        var options = new UiWindowOptions
        {
            Position = Vector2.Min(window.Position, Ui.Size - new Vector2(SmallestVisibleSize))
        };
        var previousDock = window.Dock;
        var isShown = Ui.BeginWindow(
            window.Title.AsUtf8(),
            ref window.IsOpen,
            ref window.Dock,
            options);
        if (window.Dock == UiDock.None)
        {
            window.Position = Ui.GetWindowPosition(window.Title.AsUtf8());
        }

        ActivateMovedWindow(index, previousDock);
        return isShown;
    }

    private static void ShowWindows()
    {
        if (BeginWindow(EntitiesWindow))
        {
            ShowEntities();
            Ui.EndWindow();
        }

        if (BeginWindow(MemoryWindow))
        {
            ShowMemory();
            Ui.EndWindow();
        }

        if (BeginWindow(PerformanceWindow))
        {
            ShowPerformance();
            Ui.EndWindow();
        }

        if (BeginWindow(DiagnosticsWindow))
        {
            ShowDiagnostics();
            Ui.EndWindow();
        }

        if (BeginWindow(ConsoleWindow))
        {
            ShowConsole();
            Ui.EndWindow();
        }

        if (BeginWindow(AssetsWindow))
        {
            ShowAssets();
            Ui.EndWindow();
        }

        if (BeginWindow(UiSettingsWindow))
        {
            ShowUiSettings();
            Ui.EndWindow();
        }
    }

    private static void ListWindows()
    {
        for (var i = 0; i < _windows.Count; i++)
        {
            ref var window = ref _windows[i];
            window.IsListed = i < EditorWindowCount || window.IsBegun;
            window.IsBegun = false;
        }
    }

    private static void ShowWindowMenu()
    {
        if (!Ui.BeginMenu("Window"u8))
        {
            return;
        }

        ShowWindowItem(EntitiesWindow, false);
        ShowWindowItem(MemoryWindow, false);
        ShowWindowItem(PerformanceWindow, !Profiler.IsEnabled);
        ShowWindowItem(DiagnosticsWindow, false);
        ShowWindowItem(ConsoleWindow, false);
        ShowWindowItem(AssetsWindow, false);
        ShowWindowItem(UiSettingsWindow, false);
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
        for (var i = EditorWindowCount; i < _windows.Count; i++)
        {
            if (!_windows[i].IsListed)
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
        ref var window = ref _windows[index];
        var options = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = window.IsOpen,
            IsDisabled = isDisabled
        };
        if (!Ui.MenuItem(window.Title.AsUtf8(), options))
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
        ref var window = ref _windows[index];
        window.IsOpen = true;
        _docks[(int)window.Dock].ActiveWindow = index;
    }

    private static int FindOrAddGameWindow(ReadOnlySpan<byte> title)
    {
        var index = FindWindow(title, EditorWindowCount);
        if (index >= 0)
        {
            return index;
        }

        if (_windows.Count < _windows.Capacity)
        {
            return AddWindow(title) ? _windows.Count - 1 : -1;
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

        _windows[index].Title.Destroy();
        _windows[index].Title = createdTitle;
        ResetWindow(index);
        return index;
    }

    private static int FindWindow(ReadOnlySpan<byte> title, int first)
    {
        for (var i = first; i < _windows.Count; i++)
        {
            if (_windows[i].Title.AsUtf8().SequenceEqual(title))
            {
                return i;
            }
        }

        return -1;
    }

    private static int FindUnusedWindow()
    {
        for (var i = EditorWindowCount; i < _windows.Count; i++)
        {
            if (!_windows[i].IsUsed)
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

        _ = _windows.Add(new EditorWindow { Title = createdTitle });
        ResetWindow(_windows.Count - 1);
        return true;
    }

    private static bool TryCreateTitle(ReadOnlySpan<byte> title, out StringFixed created)
    {
        created = StringFixed.Create(Memory.Allocator, title.Length);
        return created.IsAlive && created.Append(title);
    }

    private static void ResetWindow(int index)
    {
        ref var window = ref _windows[index];
        window.Position = Vector2.Zero;
        window.Dock = GetFirstDock(index);
        window.IsOpen = IsOpenAtFirst(index);
    }

    private static UiDock GetFirstDock(int index)
    {
        return index switch
        {
            EntitiesWindow => UiDock.Left,
            MemoryWindow or PerformanceWindow or DiagnosticsWindow or ConsoleWindow or AssetsWindow => UiDock.Bottom,
            _ => UiDock.Right
        };
    }

    private static bool IsOpenAtFirst(int index)
    {
        return index == EntitiesWindow;
    }

    private static void DestroyWindows()
    {
        if (_windows.IsAlive)
        {
            for (var i = 0; i < _windows.Count; i++)
            {
                _windows[i].Title.Destroy();
            }
        }

        _windows.Destroy();
        _windows = default;
        _docks.Destroy();
        _docks = default;
    }
}
