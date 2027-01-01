// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float MenuWidth = 320;
    private const int ProfileRow = 0;
    private const int BarRow = 1;
    private const int FirstPageRowCount = 2;
    private const int TimeHistoryRow = 0;
    private const int MemoryBudgetsRow = 1;
    private const int MemoryHistoryRow = 2;
    private const int TrapRow = 3;
    private const int SnapshotRow = 4;
    private const float MenuHintHeight = UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);
    private const float MenuPauseHeight = KeySize + UiSizes.Space1;
    private const float MenuToggleWidth = 32;
    private const float MenuRowTextTop = (UiSizes.RowHeight - UiTextStyles.LabelHeight) / 2;

    private static void SwitchMenu(ref DevUiMenu menu, bool isShown)
    {
        menu = default;
        menu.IsShown = isShown;
    }

    private static void ShowProfileInMenu(ref DevUiMenu menu, int focusedRow)
    {
        SwitchMenu(ref menu, true);
        menu.IsProfileShown = true;
        menu.FocusedRow = focusedRow;
    }

    private static void HandleMenuKey(ref DevUiState state, Key key)
    {
        switch (key)
        {
            case Key.UpArrow:
                MoveInMenu(ref state.Menu, -1);
                break;
            case Key.DownArrow:
                MoveInMenu(ref state.Menu, 1);
                break;
            case Key.Enter or Key.KeypadEnter or Key.Space or Key.RightArrow:
                ChooseMenuRow(ref state, 1);
                break;
            case Key.LeftArrow when state.Menu.IsProfileShown || state.Menu.FocusedRow == BarRow:
                ChooseMenuRow(ref state, -1);
                break;
            case Key.Escape or Key.Backspace or Key.LeftArrow:
                GoBackInMenu(ref state.Menu);
                break;
        }
    }

    private static void HandleMenuPress(ref DevUiState state, in InputEvent inputEvent)
    {
        Ui.NotePress(ref Ui.State, inputEvent.MouseButton, true);
        if (inputEvent.MouseButton == MouseButton.Left && FocusMenuRowUnder(ref state.Menu, inputEvent))
        {
            ChooseMenuRow(ref state, 1);
        }
    }

    private static bool FocusMenuRowUnder(ref DevUiMenu menu, in InputEvent inputEvent)
    {
        var position = (inputEvent.MousePosition + new Vector2(HalfAPixel)) / Ui.Scale;
        if (!Ui.Contains(menu.Rows, position))
        {
            return false;
        }

        menu.FocusedRow = (int)((position.Y - menu.Rows.Position.Y) / UiSizes.RowHeight);
        return true;
    }

    private static void MoveInMenu(ref DevUiMenu menu, int direction)
    {
        var rowCount = GetMenuRowCount(menu);
        menu.FocusedRow = (menu.FocusedRow + direction + rowCount) % rowCount;
    }

    private static int GetMenuRowCount(in DevUiMenu menu)
    {
        var lastProfileRow = CanTakeSnapshots ? SnapshotRow : TrapRow;
        return menu.IsProfileShown ? lastProfileRow + 1 : FirstPageRowCount;
    }

    private static void ChooseMenuRow(ref DevUiState state, int direction)
    {
        if (!state.Menu.IsProfileShown && state.Menu.FocusedRow == BarRow)
        {
            state.Bar.IsHidden = !state.Bar.IsHidden;
            return;
        }

        if (!state.Menu.IsProfileShown)
        {
            ShowProfileInMenu(ref state.Menu, TimeHistoryRow);
            return;
        }

        if (state.Menu.FocusedRow == TrapRow)
        {
            ChangeTrap(ref state, direction);
            return;
        }

        if (state.Menu.FocusedRow == SnapshotRow)
        {
            if (direction > 0)
            {
                TakeSnapshot(ref state);
            }

            return;
        }

        var view = state.Menu.FocusedRow switch
        {
            MemoryBudgetsRow => DevUiView.MemoryBudgets,
            MemoryHistoryRow => DevUiView.MemoryHistory,
            _ => DevUiView.TimeHistory
        };
        SwitchMenu(ref state.Menu, false);
        SwitchView(ref state, view);
    }

    private static void GoBackInMenu(ref DevUiMenu menu)
    {
        var hasPageBefore = menu.IsProfileShown;
        SwitchMenu(ref menu, hasPageBefore);
    }

    private static void ShowMenu(in GpuViewport gameArea)
    {
        ref var menu = ref State.Menu;
        var safeWindow = GetSafeWindow(gameArea);
        var width = Math.Min(MenuWidth, safeWindow.Size.X);
        var rowsHeight = GetMenuRowCount(menu) * UiSizes.RowHeight;
        var heightWithRows = HeaderHeight + rowsHeight + (UiSizes.Space1 * 2);
        var room = safeWindow.Size.Y - heightWithRows;
        var hintHeight = TakeRoom(ref room, MenuHintHeight);
        var keysHeight = TakeRoom(ref room, HintsHeight);
        var isPauseShown = keysHeight > 0 && !Multiplayer.IsClient;
        var pauseHeight = TakeRoom(ref room, isPauseShown ? MenuPauseHeight : 0);
        var window = new UiRectangle
        {
            Position = safeWindow.Position + new Vector2(safeWindow.Size.X - width, 0),
            Size = new Vector2(width, heightWithRows + hintHeight + keysHeight + pauseHeight)
        };
        var hintTop = window.Position.Y + heightWithRows;
        menu.Rows = new UiRectangle
        {
            Position = window.Position + new Vector2(0, HeaderHeight + UiSizes.Space1),
            Size = new Vector2(width, rowsHeight)
        };

        AddMenuSurfaces(window);
        Ui.PushClip(window);
        AddMenuTitle(window, menu.IsProfileShown);
        AddMenuRows(menu);
        if (hintHeight > 0)
        {
            AddMenuHint(window, hintTop, menu);
        }

        if (keysHeight > 0)
        {
            AddMenuKeys(window, hintTop + hintHeight, menu.IsProfileShown);
        }

        if (pauseHeight > 0)
        {
            var pauseTop = window.Position.Y + window.Size.Y - pauseHeight;
            var pausePosition = new Vector2(window.Position.X + UiSizes.Space2, pauseTop);
            AddPauseHint(ref pausePosition);
        }

        Ui.PopClip();
        AddOutline(window, true);
    }

    private static void AddMenuSurfaces(in UiRectangle window)
    {
        var bottomRight = window.Position + window.Size;
        var headerBottom = window.Position.Y + HeaderHeight;
        AddSurface(
            window.Position,
            new Vector2(bottomRight.X, headerBottom),
            Ui.Colors.BackgroundRaised,
            UiCorners.CreateRoundTop(UiSizes.RadiusMedium));
        AddSurface(
            new Vector2(window.Position.X, headerBottom),
            bottomRight,
            Ui.Colors.BackgroundPanel,
            UiCorners.CreateRoundBottom(UiSizes.RadiusMedium));
    }

    private static void AddMenuTitle(in UiRectangle window, bool isProfileShown)
    {
        var position = window.Position + new Vector2(UiSizes.Space2, (HeaderHeight - UiTextStyles.LabelHeight) / 2);
        AddRowLine(window, window.Position.Y + HeaderHeight);
        if (!isProfileShown)
        {
            AddBarText(
                ref position,
                "Debug"u8,
                UiTextStyle.LabelStrong,
                Ui.Colors.Text);
            ref readonly var bar = ref State.Bar;
            position.X = Math.Max(position.X, window.Position.X + window.Size.X - MeasureBarNumbers(bar));
            AddBarNumbers(ref position, bar);
            return;
        }

        var path = "Debug / "u8;
        Ui.AddText(position, path, Ui.Colors.TextMuted);
        position.X += Ui.MeasureText(path).X;
        Ui.AddText(position, "Profile"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
    }

    private static void AddMenuRows(in DevUiMenu menu)
    {
        Ui.AddRectangle(GetMenuRow(menu, menu.FocusedRow), Ui.Colors.Accent);
        if (!menu.IsProfileShown)
        {
            AddMenuRowName(menu, ProfileRow, "Profile"u8);
            var profileRow = GetMenuRow(menu, ProfileRow);
            AddMenuChevron(
                profileRow,
                profileRow.Position.X + profileRow.Size.X - UiSizes.Space2 - UiSizes.Chevron,
                UiIcon.ChevronRight,
                GetMenuRowColor(menu, ProfileRow));
            AddMenuRowName(menu, BarRow, "Title bar when closed"u8);
            AddToggleValue(menu, BarRow, !State.Bar.IsHidden);
            return;
        }

        AddMenuRowName(menu, TimeHistoryRow, "Time history"u8);
        AddToggleValue(menu, TimeHistoryRow, false);
        AddMenuRowName(menu, MemoryBudgetsRow, "Memory budgets"u8);
        AddToggleValue(menu, MemoryBudgetsRow, false);
        AddMenuRowName(menu, MemoryHistoryRow, "Memory history"u8);
        AddToggleValue(menu, MemoryHistoryRow, false);
        AddMenuRowName(menu, TrapRow, "Profile trap"u8);
        AddTrapValue(menu);
        if (CanTakeSnapshots)
        {
            AddMenuRowName(menu, SnapshotRow, "Take memory snapshot"u8);
        }
    }

    private static UiRectangle GetMenuRow(in DevUiMenu menu, int row)
    {
        return new UiRectangle
        {
            Position = menu.Rows.Position + new Vector2(0, row * UiSizes.RowHeight),
            Size = new Vector2(menu.Rows.Size.X, UiSizes.RowHeight)
        };
    }

    private static void AddMenuRowName(
        in DevUiMenu menu,
        int row,
        StringSpan name)
    {
        var position = GetMenuRow(menu, row).Position + new Vector2(UiSizes.Space2, MenuRowTextTop);
        Ui.AddText(position, name, GetMenuRowColor(menu, row));
    }

    private static Color GetMenuRowColor(in DevUiMenu menu, int row)
    {
        return row == menu.FocusedRow ? Ui.Colors.OnAccent : Ui.Colors.Text;
    }

    private static void AddToggleValue(
        in DevUiMenu menu,
        int row,
        bool isOn)
    {
        var rectangle = GetMenuRow(menu, row);
        var value = isOn ? "On"u8 : "Off"u8;
        var width = (MenuToggleWidth + Ui.MeasureText(value, UiTextStyle.Value).X) / 2;
        var right = rectangle.Position.X + rectangle.Size.X - UiSizes.Space2;
        var color = row == menu.FocusedRow ? Ui.Colors.OnAccent : Ui.Colors.TextMuted;
        if (isOn)
        {
            var chip = new UiRectangle
            {
                Position = new Vector2(right - MenuToggleWidth, rectangle.Position.Y + ((UiSizes.RowHeight - UiTextStyles.LabelLineHeight) / 2)),
                Size = new Vector2(MenuToggleWidth, UiTextStyles.LabelLineHeight)
            };
            var options = new UiRectangleOptions { Corners = UiCorners.CreateRound(UiSizes.RadiusSmall) };
            Ui.AddRectangle(chip, Ui.Colors.ToggleOn, options);
            color = Ui.Colors.OnToggle;
        }

        Ui.AddText(new Vector2(right - width, rectangle.Position.Y + MenuRowTextTop), value, UiTextStyle.Value, color);
    }

    private static void AddTrapValue(in DevUiMenu menu)
    {
        var row = GetMenuRow(menu, TrapRow);
        var color = GetMenuRowColor(menu, TrapRow);
        var rate = State.Trap.Rate;
        ref var value = ref Ui.State.Text;
        value.Clear();
        _ = rate == DevUiTrapRate.Off ? value.Append("Off"u8) : value.AppendFormat("Below {0} FPS"u8, GetTrapFrameRate(rate));
        var nextLeft = row.Position.X + row.Size.X - UiSizes.Space2 - UiSizes.Chevron;
        var valueLeft = nextLeft - UiSizes.Space1 - Ui.MeasureText(value, UiTextStyle.Value).X;
        var previousLeft = valueLeft - UiSizes.Space1 - UiSizes.Chevron;
        AddMenuChevron(
            row,
            previousLeft,
            UiIcon.ChevronLeft,
            color);
        Ui.AddText(new Vector2(valueLeft, row.Position.Y + MenuRowTextTop), value, UiTextStyle.Value, color);
        AddMenuChevron(
            row,
            nextLeft,
            UiIcon.ChevronRight,
            color);
    }

    private static void AddMenuChevron(
        in UiRectangle row,
        float left,
        UiIcon icon,
        Color color)
    {
        var chevron = new UiRectangle
        {
            Position = new Vector2(left, row.Position.Y + ((UiSizes.RowHeight - UiSizes.Chevron) / 2)),
            Size = new Vector2(UiSizes.Chevron)
        };
        Ui.AddIcon(chevron, icon, color);
    }

    private static void AddMenuHint(
        in UiRectangle window,
        float top,
        in DevUiMenu menu)
    {
        AddRowLine(window, top);
        var textTop = UiSizes.Space1 + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(window.Position.X + UiSizes.Space2, top + textTop);
        Ui.AddText(position, GetMenuHint(menu), Ui.Colors.TextMuted);
    }

    private static StringSpan GetMenuHint(in DevUiMenu menu)
    {
        if (State.MemorySnapshots.Notice != DevUiMemorySnapshotNotice.None)
        {
            return GetSnapshotNotice(ref Ui.State);
        }

        if (State.Pause.IsGamePaused)
        {
            return "The game is paused."u8;
        }

        if (!menu.IsProfileShown && menu.FocusedRow == BarRow)
        {
            return "Keeps this title bar here when the menu closes."u8;
        }

        if (!menu.IsProfileShown)
        {
            return "Opening this menu doesn't pause the game."u8;
        }

        return menu.FocusedRow switch
        {
            MemoryBudgetsRow => "What each budget uses. It fills the screen."u8,
            MemoryHistoryRow => "Memory since the game started. It fills the screen."u8,
            TrapRow => "Pauses the game on a slow frame and shows it."u8,
            SnapshotRow => "Saves all that is in memory now to a file."u8,
            _ => "One frame, thread by thread. It fills the screen."u8
        };
    }

    private static void AddMenuKeys(
        in UiRectangle window,
        float top,
        bool isProfileShown)
    {
        AddRowLine(window, top);
        var position = new Vector2(window.Position.X + UiSizes.Space2, top + UiSizes.Space1);
        AddHint(
            ref position,
            "↑↓"u8,
            "D-pad"u8,
            "Move"u8);
        AddHint(
            ref position,
            "←→"u8,
            "←→"u8,
            "Change"u8);
        AddHint(
            ref position,
            "Enter"u8,
            "A"u8,
            "Select"u8);
        AddHint(
            ref position,
            "Esc"u8,
            "B"u8,
            isProfileShown ? "Back"u8 : "Close"u8);
    }
}
