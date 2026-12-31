// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float MenuWidth = 320;
    private const int TimelineRow = 0;
    private const int TrapRow = 1;
    private const int ProfileRowCount = 2;
    private const float MenuHintHeight = UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);
    private const float SmallestMenuValueWidth = 32;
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
            case Key.LeftArrow when state.Menu.IsProfileShown:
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
        return menu.IsProfileShown ? ProfileRowCount : 1;
    }

    private static void ChooseMenuRow(ref DevUiState state, int direction)
    {
        if (!state.Menu.IsProfileShown)
        {
            ShowProfileInMenu(ref state.Menu, TimelineRow);
            return;
        }

        if (state.Menu.FocusedRow == TrapRow)
        {
            ChangeTrap(ref state, direction);
            return;
        }

        SwitchMenu(ref state.Menu, false);
        SwitchTimeline(ref state, true);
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
        var window = new UiRectangle
        {
            Position = safeWindow.Position + new Vector2(safeWindow.Size.X - width, 0),
            Size = new Vector2(width, heightWithRows + hintHeight + keysHeight)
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
            Ui.AddText(position, "Debug"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
            return;
        }

        var path = "Debug / "u8;
        Ui.AddText(position, path, Ui.Colors.TextMuted);
        position.X += Ui.MeasureText(path).X;
        Ui.AddText(position, "Profile"u8, UiTextStyle.LabelStrong, Ui.Colors.Text);
    }

    private static void AddMenuRows(in DevUiMenu menu)
    {
        var focusedRow = GetMenuRow(menu, menu.FocusedRow);
        Ui.AddRectangle(focusedRow, Ui.Colors.Accent);
        if (!menu.IsProfileShown)
        {
            AddMenuRowName(menu, 0, "Profile"u8);
            var chevronLeft = focusedRow.Position.X + focusedRow.Size.X - UiSizes.Space2 - UiSizes.Chevron;
            AddMenuChevron(
                focusedRow,
                chevronLeft,
                UiIcon.ChevronRight,
                Ui.Colors.OnAccent);
            return;
        }

        AddMenuRowName(menu, TimelineRow, "Timeline"u8);
        AddTimelineValue(menu);
        AddMenuRowName(menu, TrapRow, "Profile trap"u8);
        AddTrapValue(menu);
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
        Ui.AddText(position, name, row == menu.FocusedRow ? Ui.Colors.OnAccent : Ui.Colors.Text);
    }

    private static void AddTimelineValue(in DevUiMenu menu)
    {
        var row = GetMenuRow(menu, TimelineRow);
        var value = "Off"u8;
        var width = (SmallestMenuValueWidth + Ui.MeasureText(value, UiTextStyle.Value).X) / 2;
        var position = row.Position + new Vector2(row.Size.X - UiSizes.Space2 - width, MenuRowTextTop);
        Ui.AddText(position, value, UiTextStyle.Value, menu.FocusedRow == TimelineRow ? Ui.Colors.OnAccent : Ui.Colors.TextMuted);
    }

    private static void AddTrapValue(in DevUiMenu menu)
    {
        var row = GetMenuRow(menu, TrapRow);
        var color = menu.FocusedRow == TrapRow ? Ui.Colors.OnAccent : Ui.Colors.Text;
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
        if (!menu.IsProfileShown)
        {
            return State.Timeline.IsGamePaused ? "The game is paused."u8 : "The game runs on while this menu is open."u8;
        }

        return menu.FocusedRow == TrapRow ? "Pauses on a slow frame and shows its timeline."u8 : "One frame, thread by thread. It fills the screen."u8;
    }

    private static void AddMenuKeys(
        in UiRectangle window,
        float top,
        bool isProfileShown)
    {
        AddRowLine(window, top);
        var position = new Vector2(window.Position.X + UiSizes.Space2, top + UiSizes.Space1);
        if (isProfileShown)
        {
            AddHint(ref position, "↑↓"u8, "Move"u8);
            AddHint(ref position, "←→"u8, "Change"u8);
        }

        AddHint(ref position, "Enter"u8, "Select"u8);
        AddHint(ref position, "Esc"u8, isProfileShown ? "Back"u8 : "Close"u8);
    }
}
