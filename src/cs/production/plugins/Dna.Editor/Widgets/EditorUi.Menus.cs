// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const int MenuBarIndex = 1;

    public static float MenuBarHeight => Sizes.HeaderHeight;

    private static float MenuTitleTop => (MenuBarHeight - Sizes.RowHeight) / 2;

    private static float MenuTitlePaddingX => Sizes.Space2;

    private static float ShortcutSpacing => Sizes.Space4 + Sizes.Space2;

    public static void BeginMenuBar()
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (Ui.IsInLayer)
        {
            Checks.Fail("EditorUi.BeginMenuBar was called inside a window: the menu bar goes before or after the windows."u8);
            return;
        }

        ref var bar = ref state.Windows[MenuBarIndex];
        bar.Id = Ui.GetId("#menu bar"u8);
        bar.Size = new Vector2(Ui.Size.X, MenuBarHeight);
        bar.LastFrame = ui.FrameCount;
        state.MenuTitles = default;
        state.MenuToOpenId = 0;
        BeginWindowLayer(MenuBarIndex, UiLayerLevel.MenuBar);
        UpdateFreeArea();
        var line = new UiRectangle
        {
            Position = new Vector2(0, MenuBarHeight - Sizes.BorderWidth),
            Size = new Vector2(Ui.Size.X, Sizes.BorderWidth)
        };
        Ui.AddRectangle(GetWindowRectangle(bar), Ui.Colors.BackgroundPanel);
        Ui.AddRectangle(line, Ui.Colors.Divider);
        BeginLayout(
            new Vector2(Sizes.Space1, MenuTitleTop),
            Ui.Size.X - (Sizes.Space1 * 2),
            0);
    }

    public static void EndMenuBar()
    {
        ref var state = ref State;
        if (state.WindowIndex != MenuBarIndex)
        {
            Checks.Fail("EditorUi.EndMenuBar was called without an EditorUi.BeginMenuBar, or before EditorUi.EndMenu."u8);
            return;
        }

        _ = EndLayout();
        SwitchMenuWithKeys(ref state);
        if (state.MenuToOpenId != 0)
        {
            OpenMenu(ref state, state.MenuToOpenId);
        }

        state.IsMenuOpen = state.MenuTitles.IsShown;
        EndWindowLayer();
    }

    public static bool BeginMenu(ReadOnlySpan<byte> label)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (state.WindowIndex != MenuBarIndex)
        {
            Checks.Fail("EditorUi.BeginMenu goes between EditorUi.BeginMenuBar and EditorUi.EndMenuBar, and a menu can't be inside a menu."u8);
            return false;
        }

        var text = Ui.GetLabel(label);
        var id = Ui.GetId(label);
        var title = PlaceMenuTitle(Ui.MeasureText(text).X + (MenuTitlePaddingX * 2));
        var isClicked = Ui.Press(
            id,
            title,
            out var isHovered,
            out _);
        var isSwitchedTo = isHovered && state.IsMenuOpen && state.OpenPopupId != 0 && state.OpenPopupId != id;
        if (isSwitchedTo)
        {
            state.MenuToOpenId = id;
        }
        else if (isClicked && state.OpenPopupId != id)
        {
            ui.FocusedId = id;
        }

        var isKeyPressed = Focus(id, title, out var isFocused);
        var isOpen = HandlePopup(
            id,
            isClicked || HandleListKeys(id, isKeyPressed),
            isHovered);

        Ui.NoteNeighbor(
            ref state.MenuTitles,
            id,
            isOpen);
        DrawMenuTitle(
            title,
            text,
            isOpen || isHovered);
        if (isFocused && !isOpen)
        {
            AddFocusOutline(title, Sizes.RadiusMedium, RowFocusOffset);
        }

        if (!isOpen)
        {
            return false;
        }

        BeginPopup(id, title);
        BeginMenuItems(ref state);
        return true;
    }

    public static void EndMenu()
    {
        ref var state = ref State;
        if (!state.IsInMenu || state.OuterWindowIndex != MenuBarIndex)
        {
            Checks.Fail("EditorUi.EndMenu was called without an EditorUi.BeginMenu that returned true."u8);
            return;
        }

        EndMenuItems(ref state);
    }

    public static bool BeginContextMenu()
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (IsInPopup(ref state) || state.WindowIndex < 0)
        {
            Checks.Fail("EditorUi.BeginContextMenu goes after a widget in a window, and not in a list or a menu."u8);
            return false;
        }

        ref readonly var item = ref GetLayout(ref state).LastItem;
        if (item.Id == 0)
        {
            Checks.Fail("EditorUi.BeginContextMenu goes after a widget that can have focus, such as a button or a row."u8);
            return false;
        }

        Ui.PushHash(item.Id);
        var id = Ui.GetId("#context menu"u8);
        Ui.PopId();
        var isRightClicked = ui.IsRightPressed && Ui.IsHovered(item.Rectangle);
        var isKeyPressed = ui.ContextMenuKeyId == item.Id;
        if (isRightClicked || isKeyPressed)
        {
            OpenContextMenu(
                ref state,
                id,
                isRightClicked ? new UiRectangle { Position = ui.MousePosition } : item.Rectangle);
        }
        else if (state.OpenPopupId == id && ui.IsRightPressed)
        {
            ClosePopup();
        }

        if (state.OpenPopupId != id)
        {
            if (ui.FocusedId == id)
            {
                ui.FocusedId = item.Id;
                ui.Focusable.IsShown = true;
            }

            return false;
        }

        var isChosenWithKeys = Ui.Focus(id, out _);
        if (HandleListKeys(id, isChosenWithKeys) || !HandlePopup(
            id,
            false,
            false))
        {
            ClosePopup();
            return false;
        }

        BeginPopup(id, state.ContextMenuAnchor);
        BeginMenuItems(ref state);
        return true;
    }

    public static void EndContextMenu()
    {
        ref var state = ref State;
        if (!state.IsInMenu || state.OuterWindowIndex == MenuBarIndex)
        {
            Checks.Fail("EditorUi.EndContextMenu was called without an EditorUi.BeginContextMenu that returned true."u8);
            return;
        }

        EndMenuItems(ref state);
    }

    public static bool MenuItem(ReadOnlySpan<byte> label)
    {
        return MenuItem(label, default);
    }

    public static bool MenuItem(ReadOnlySpan<byte> label, in EditorUiMenuItemOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (!state.IsInMenu)
        {
            Checks.Fail("EditorUi.MenuItem goes between an EditorUi.BeginMenu or an EditorUi.BeginContextMenu that returned true and its end."u8);
            return false;
        }

        state.IsMenuCheckable |= options.IsCheckable || options.IsChecked;
        var labelLeft = state.Windows[PopupIndex].HasCheckColumn ? OptionLabelLeft : OptionPaddingX;
        var text = Ui.GetLabel(label);
        var shortcutWidth = options.Shortcut.IsEmpty ? 0 : ShortcutSpacing + Ui.MeasureText(options.Shortcut, UiTextStyle.Value).X;
        var labelWidth = Ui.MeasureText(text).X + shortcutWidth + OptionPaddingX;
        state.MenuLabelsWidth = Math.Max(state.MenuLabelsWidth, labelWidth);
        var width = Math.Max(state.PopupLayout.ContentWidth, labelLeft + labelWidth);
        if (!TryPlaceItem(new Vector2(width, Sizes.RowHeight), out var item))
        {
            return false;
        }

        var isLit = false;
        var isClicked = false;
        if (!options.IsDisabled)
        {
            var id = Ui.GetId(label);
            isClicked = Ui.Press(
                id,
                item,
                out isLit,
                out _);
            if (ui.FocusedId == state.OpenPopupId)
            {
                if (isLit && ui.MouseMovement != Vector2.Zero)
                {
                    state.HighlightedId = id;
                }

                isLit = Highlight(id, item, false);
                isClicked |= isLit && state.IsHighlightedChosen;
            }
        }

        DrawMenuItem(
            item,
            text,
            labelLeft,
            options,
            isLit);
        if (isClicked)
        {
            ClosePopup();
        }

        return isClicked;
    }

    private static void InitializeMenuBar()
    {
        ref var state = ref State;
        var bar = new EditorUiWindow { IsMenuBar = true };
        _ = state.Windows.Add(bar);
        state.MenuTitles = default;
        state.IsMenuOpen = false;
        state.IsInMenu = false;
        state.IsMenuCheckable = false;
        state.MenuLabelsWidth = 0;
        state.ContextMenuAnchor = default;
    }

    private static void BeginMenuItems(ref EditorUiState state)
    {
        state.IsInMenu = true;
        state.IsMenuCheckable = false;
        state.MenuLabelsWidth = 0;
    }

    private static void EndMenuItems(ref EditorUiState state)
    {
        var labelLeft = state.IsMenuCheckable ? OptionLabelLeft : OptionPaddingX;
        EndPopup();
        ref var popup = ref state.Windows[PopupIndex];
        popup.HasCheckColumn = state.IsMenuCheckable;
        popup.ContentSize.X = Math.Max(popup.ContentSize.X, labelLeft + state.MenuLabelsWidth);
    }

    private static UiRectangle PlaceMenuTitle(float width)
    {
        ref var layout = ref GetLayout(ref State);
        var title = new UiRectangle
        {
            Position = layout.Cursor,
            Size = new Vector2(width, Sizes.RowHeight)
        };
        layout.Cursor = layout.Cursor with { X = layout.Cursor.X + width };
        return title;
    }

    private static void OpenContextMenu(
        ref EditorUiState state,
        uint id,
        in UiRectangle anchor)
    {
        ref var ui = ref Ui.State;
        if (state.OpenPopupId != id)
        {
            ClosePopup();
        }

        SetOpenPopup(ref state, id);
        ui.FocusedId = id;
        ui.Focusable.IsShown = true;
        state.ContextMenuAnchor = anchor;
    }

    private static void OpenMenu(ref EditorUiState state, uint id)
    {
        ref var ui = ref Ui.State;
        if (ui.FocusedId == state.OpenPopupId)
        {
            ui.FocusedId = id;
        }

        SetOpenPopup(ref state, id);
        state.HighlightedId = 0;
    }

    private static void SwitchMenuWithKeys(ref EditorUiState state)
    {
        ref var ui = ref Ui.State;
        ref readonly var titles = ref state.MenuTitles;
        var direction = ui.Keys.Arrows.X;
        if (!titles.IsShown || ui.Keys.Id != state.OpenPopupId || direction == 0)
        {
            return;
        }

        var next = direction > 0 ? titles.AfterId : titles.BeforeId;
        if (next == 0)
        {
            next = direction > 0 ? titles.FirstId : titles.LastId;
        }

        state.MenuToOpenId = next;
    }

    private static void DrawMenuTitle(
        in UiRectangle title,
        ReadOnlySpan<byte> text,
        bool isLit)
    {
        if (isLit)
        {
            AddRoundRectangle(title, Sizes.RadiusMedium, Ui.Colors.BackgroundRaised);
        }

        Ui.AddText(title.Position + new Vector2(MenuTitlePaddingX, RowTextTop), text, Ui.Colors.Text);
    }

    private static void DrawMenuItem(
        in UiRectangle item,
        ReadOnlySpan<byte> text,
        float labelLeft,
        in EditorUiMenuItemOptions options,
        bool isLit)
    {
        var color = isLit ? Ui.Colors.OnAccent : options.IsDisabled ? Ui.Colors.TextMuted : Ui.Colors.Text;
        var shortcutColor = isLit ? Ui.Colors.OnAccent : options.IsDisabled ? Ui.Colors.BorderStrong : Ui.Colors.TextMuted;
        if (isLit)
        {
            AddRoundRectangle(item, Sizes.RadiusMedium, Ui.Colors.Accent);
        }

        if (options.IsChecked)
        {
            var mark = new UiRectangle
            {
                Position = item.Position + new Vector2(OptionPaddingX, OptionMarkTop),
                Size = new Vector2(Sizes.Icon)
            };
            Ui.AddIcon(mark, UiIcon.Check, color);
        }

        Ui.AddText(item.Position + new Vector2(labelLeft, RowTextTop), text, color);
        if (!options.Shortcut.IsEmpty)
        {
            var shortcutLeft = item.Size.X - OptionPaddingX - Ui.MeasureText(options.Shortcut, UiTextStyle.Value).X;
            var shortcutTop = (Sizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
            Ui.AddText(
                item.Position + new Vector2(shortcutLeft, shortcutTop),
                options.Shortcut,
                UiTextStyle.Value,
                shortcutColor);
        }
    }
}
