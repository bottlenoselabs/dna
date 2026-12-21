// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumGameWindowCount = 16;

    private static readonly UiWindowOptions EntitiesWindowOptions = new() { Position = new Vector2(288, 72) };
    private static readonly UiWindowOptions MemoryWindowOptions = new() { Position = new Vector2(312, 100) };
    private static readonly UiWindowOptions PerformanceWindowOptions = new() { Position = new Vector2(160, 128) };

    private static ArrayFixed<GameWindow> _gameWindows;
    private static bool _isEntitiesOpen;
    private static bool _isMemoryOpen;
    private static bool _isPerformanceOpen;

    public static bool BeginWindow(ReadOnlySpan<byte> title, in UiWindowOptions options)
    {
        if (!_isShown || !_gameWindows.IsAlive)
        {
            return false;
        }

        var index = FindOrAddGameWindow(title);
        if (index < 0)
        {
            return false;
        }

        ref var window = ref _gameWindows[index];
        window.IsBegun = true;
        return Ui.BeginWindow(
            title,
            ref window.IsOpen,
            options);
    }

    public static void EndWindow()
    {
        Ui.EndWindow();
    }

    private static void ShowWindows()
    {
        if (Ui.BeginWindow(
            "Entities"u8,
            ref _isEntitiesOpen,
            EntitiesWindowOptions))
        {
            ShowEntities();
            Ui.EndWindow();
        }

        if (Ui.BeginWindow(
            "Memory"u8,
            ref _isMemoryOpen,
            MemoryWindowOptions))
        {
            ShowMemory();
            Ui.EndWindow();
        }

        if (Ui.BeginWindow(
            "Performance"u8,
            ref _isPerformanceOpen,
            PerformanceWindowOptions))
        {
            ShowPerformance();
            Ui.EndWindow();
        }
    }

    private static void ShowWindowMenu()
    {
        if (Ui.BeginMenu("Window"u8))
        {
            ShowWindowItem("Entities"u8, ref _isEntitiesOpen, false);
            ShowWindowItem("Memory"u8, ref _isMemoryOpen, false);
            ShowWindowItem("Performance"u8, ref _isPerformanceOpen, !Profiler.IsEnabled);
            ShowGameWindowItems();
            Ui.EndMenu();
        }

        for (var i = 0; i < _gameWindows.Count; i++)
        {
            _gameWindows[i].IsBegun = false;
        }
    }

    private static void ShowGameWindowItems()
    {
        var isFirst = true;
        for (var i = 0; i < _gameWindows.Count; i++)
        {
            ref var window = ref _gameWindows[i];
            if (!window.IsBegun)
            {
                continue;
            }

            if (isFirst)
            {
                Ui.Separator();
                isFirst = false;
            }

            ShowWindowItem(window.Title.AsUtf8(), ref window.IsOpen, false);
        }
    }

    private static void ShowWindowItem(
        ReadOnlySpan<byte> title,
        ref bool isOpen,
        bool isDisabled)
    {
        var options = new UiMenuItemOptions
        {
            IsCheckable = true,
            IsChecked = isOpen,
            IsDisabled = isDisabled
        };
        if (Ui.MenuItem(title, options))
        {
            isOpen = !isOpen;
        }
    }

    private static int FindOrAddGameWindow(ReadOnlySpan<byte> title)
    {
        for (var i = 0; i < _gameWindows.Count; i++)
        {
            if (_gameWindows[i].Title.AsUtf8().SequenceEqual(title))
            {
                return i;
            }
        }

        if (_gameWindows.Count == MaximumGameWindowCount)
        {
            Checks.Fail("The in-game editor has {0} of the game's windows, as many as it can hold."u8, MaximumGameWindowCount);
            return -1;
        }

        var window = new GameWindow { Title = StringFixed.Create(Memory.Allocator, title.Length) };
        if (!window.Title.IsAlive)
        {
            return -1;
        }

        _ = window.Title.Append(title);
        _ = _gameWindows.Add(window);
        return _gameWindows.Count - 1;
    }

    private static void DestroyGameWindows()
    {
        if (_gameWindows.IsAlive)
        {
            for (var i = 0; i < _gameWindows.Count; i++)
            {
                _gameWindows[i].Title.Destroy();
            }
        }

        _gameWindows.Destroy();
        _gameWindows = default;
    }
}
