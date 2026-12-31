// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const float MenuWidth = 320;
    private const float MenuRowsHeight = UiSizes.RowHeight + (UiSizes.Space1 * 2);
    private const float MenuHintHeight = UiTextStyles.LabelLineHeight + (UiSizes.Space1 * 2);
    private const float SmallestMenuValueWidth = 32;

    private static void SwitchMenu(ref DevUiMenu menu, bool isShown)
    {
        menu = default;
        menu.IsShown = isShown;
    }

    private static void HandleMenuKey(ref DevUiState state, Key key)
    {
        switch (key)
        {
            case Key.Enter or Key.KeypadEnter or Key.Space or Key.RightArrow:
            case Key.LeftArrow when state.Menu.IsProfileShown:
                ChooseMenuRow(ref state);
                break;
            case Key.Escape or Key.Backspace or Key.LeftArrow:
                GoBackInMenu(ref state.Menu);
                break;
        }
    }

    private static void HandleMenuPress(ref DevUiState state, in InputEvent inputEvent)
    {
        Ui.NotePress(ref Ui.State, inputEvent.MouseButton, true);
        var position = (inputEvent.MousePosition + new Vector2(HalfAPixel)) / Ui.Scale;
        if (inputEvent.MouseButton == MouseButton.Left && Ui.Contains(state.Menu.Row, position))
        {
            ChooseMenuRow(ref state);
        }
    }

    private static void ChooseMenuRow(ref DevUiState state)
    {
        if (!state.Menu.IsProfileShown)
        {
            state.Menu.IsProfileShown = true;
            return;
        }

        SwitchMenu(ref state.Menu, false);
        SwitchTimeline(ref state.Timeline, true);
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
        var room = safeWindow.Size.Y - HeaderHeight - MenuRowsHeight;
        var hintHeight = TakeRoom(ref room, MenuHintHeight);
        var keysHeight = TakeRoom(ref room, HintsHeight);
        var window = new UiRectangle
        {
            Position = safeWindow.Position + new Vector2(safeWindow.Size.X - width, 0),
            Size = new Vector2(width, HeaderHeight + MenuRowsHeight + hintHeight + keysHeight)
        };
        var rowsTop = window.Position.Y + HeaderHeight;
        var hintTop = rowsTop + MenuRowsHeight;
        menu.Row = new UiRectangle
        {
            Position = new Vector2(window.Position.X, rowsTop + UiSizes.Space1),
            Size = new Vector2(width, UiSizes.RowHeight)
        };

        AddMenuSurfaces(window);
        Ui.PushClip(window);
        AddMenuTitle(window, menu.IsProfileShown);
        AddMenuRow(menu);
        if (hintHeight > 0)
        {
            AddMenuHint(window, hintTop, menu.IsProfileShown);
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

    private static void AddMenuRow(in DevUiMenu menu)
    {
        var row = menu.Row;
        Ui.AddRectangle(row, Ui.Colors.Accent);
        var textTop = row.Position.Y + ((UiSizes.RowHeight - UiTextStyles.LabelHeight) / 2);
        var right = row.Position.X + row.Size.X - UiSizes.Space2;
        var name = menu.IsProfileShown ? "Timeline"u8 : "Profile"u8;
        Ui.AddText(new Vector2(row.Position.X + UiSizes.Space2, textTop), name, Ui.Colors.OnAccent);
        if (menu.IsProfileShown)
        {
            var value = "Off"u8;
            var left = right - ((SmallestMenuValueWidth + Ui.MeasureText(value, UiTextStyle.Value).X) / 2);
            Ui.AddText(new Vector2(left, textTop), value, UiTextStyle.Value, Ui.Colors.OnAccent);
            return;
        }

        var chevron = new UiRectangle
        {
            Position = new Vector2(right - UiSizes.Chevron, row.Position.Y + ((UiSizes.RowHeight - UiSizes.Chevron) / 2)),
            Size = new Vector2(UiSizes.Chevron)
        };
        Ui.AddIcon(chevron, UiIcon.ChevronRight, Ui.Colors.OnAccent);
    }

    private static void AddMenuHint(
        in UiRectangle window,
        float top,
        bool isProfileShown)
    {
        AddRowLine(window, top);
        var textTop = UiSizes.Space1 + ((UiTextStyles.LabelLineHeight - UiTextStyles.LabelHeight) / 2);
        var position = new Vector2(window.Position.X + UiSizes.Space2, top + textTop);
        var gameHint = State.Timeline.IsGamePaused ? "The game is paused."u8 : "The game runs on while this menu is open."u8;
        Ui.AddText(position, isProfileShown ? "One frame, thread by thread. It fills the screen."u8 : gameHint, Ui.Colors.TextMuted);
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
            AddHint(ref position, "←→"u8, "Change"u8);
        }

        AddHint(ref position, "Enter"u8, "Select"u8);
        AddHint(ref position, "Esc"u8, isProfileShown ? "Back"u8 : "Close"u8);
    }
}
