// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int EntitiesWindow = 0;
    private const int MemoryWindow = 1;
    private const int PerformanceWindow = 2;
    private const int EditorWindowCount = 3;
    private const int MaximumGameWindowCount = 16;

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
            AddWindow("Entities"u8, UiDock.Left, true) &&
            AddWindow("Memory"u8, UiDock.Bottom, false) &&
            AddWindow("Performance"u8, UiDock.Bottom, false);
    }

    private static bool BeginWindow(int index)
    {
        ref var window = ref _windows[index];
        if (window.Dock != UiDock.None && _docks[(int)window.Dock].ShownWindow != index)
        {
            return false;
        }

        var previousDock = window.Dock;
        var isShown = Ui.BeginWindow(
            window.Title.AsUtf8(),
            ref window.IsOpen,
            ref window.Dock,
            default);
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
        ShowGameWindowItems();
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

        window.IsOpen = !window.IsOpen;
        if (window.IsOpen)
        {
            _docks[(int)window.Dock].ActiveWindow = index;
        }
    }

    private static int FindOrAddGameWindow(ReadOnlySpan<byte> title)
    {
        for (var i = EditorWindowCount; i < _windows.Count; i++)
        {
            if (_windows[i].Title.AsUtf8().SequenceEqual(title))
            {
                return i;
            }
        }

        if (_windows.Count == _windows.Capacity)
        {
            Checks.Fail("The in-game editor has {0} of the game's windows, as many as it can hold."u8, MaximumGameWindowCount);
            return -1;
        }

        return AddWindow(title, UiDock.Right, false) ? _windows.Count - 1 : -1;
    }

    private static bool AddWindow(
        ReadOnlySpan<byte> title,
        UiDock dock,
        bool isOpen)
    {
        var window = new EditorWindow
        {
            Title = StringFixed.Create(Memory.Allocator, title.Length),
            Dock = dock,
            IsOpen = isOpen
        };
        if (!window.Title.IsAlive)
        {
            return false;
        }

        _ = window.Title.Append(title);
        _ = _windows.Add(window);
        return true;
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
