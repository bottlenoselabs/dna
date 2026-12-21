// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    public const float MenuBarHeight = UiSizes.HeaderHeight;

    private const int MenuBarIndex = 1;
    private const int MenuBarTextLayer = -3;
    private const float MenuTitleTop = (MenuBarHeight - UiSizes.RowHeight) / 2;
    private const float MenuTitlePaddingX = UiSizes.Space2;
    private const float ShortcutSpacing = UiSizes.Space4 + UiSizes.Space2;
    private const float MenuBarTextRight = UiSizes.Space1 + MenuTitlePaddingX;

    public static void BeginMenuBar()
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.BeginMenuBar was called inside a window: the menu bar goes before or after the windows."u8);
            return;
        }

        ref var bar = ref state.Windows[MenuBarIndex];
        bar.Id = GetId("#menu bar"u8);
        bar.Size = new Vector2(Size.X, MenuBarHeight);
        bar.LastFrame = state.FrameCount;
        state.WindowIndex = MenuBarIndex;
        state.MenuTitles = default;
        state.MenuToOpenId = 0;
        StartQuadRun(MenuBarIndex);
        PushHash(bar.Id);
        var line = new UiRectangle
        {
            Position = new Vector2(0, MenuBarHeight - UiSizes.BorderWidth),
            Size = new Vector2(Size.X, UiSizes.BorderWidth)
        };
        AddRectangle(GetWindowRectangle(bar), UiColors.BackgroundPanel);
        AddRectangle(line, UiColors.Divider);
        BeginLayout(
            new Vector2(UiSizes.Space1, MenuTitleTop),
            Size.X - (UiSizes.Space1 * 2),
            0);
    }

    public static void EndMenuBar()
    {
        ref var state = ref State;
        if (state.WindowIndex != MenuBarIndex)
        {
            Checks.Fail("Ui.EndMenuBar was called without a Ui.BeginMenuBar, or before Ui.EndMenu."u8);
            return;
        }

        _ = EndLayout();
        SwitchMenuWithKeys(ref state);
        if (state.MenuToOpenId != 0)
        {
            OpenMenu(ref state, state.MenuToOpenId);
        }

        state.IsMenuOpen = state.MenuTitles.IsShown;
        state.Ids.RemoveAt(state.Ids.Count - 1);
        EndWindowQuads();
    }

    public static void AddMenuBarText(ReadOnlySpan<byte> utf8, Vector4 color)
    {
        ref var state = ref State;
        if (state.WindowIndex >= 0)
        {
            Checks.Fail("Ui.AddMenuBarText was called inside a window: the menu bar's text goes before or after the windows."u8);
            return;
        }

        var width = MeasureText(utf8).X;
        var position = new Vector2(MathF.Floor(Size.X - MenuBarTextRight - width), HeaderTextTop);
        StartQuadRun(MenuBarTextLayer);
        AddText(position, utf8, color);
        StartQuadRun(-1);
    }

    public static bool BeginMenu(ReadOnlySpan<byte> label)
    {
        ref var state = ref State;
        if (state.WindowIndex != MenuBarIndex)
        {
            Checks.Fail("Ui.BeginMenu goes between Ui.BeginMenuBar and Ui.EndMenuBar, and a menu can't be inside a menu."u8);
            return false;
        }

        var text = GetLabel(label);
        var id = GetId(label);
        var title = PlaceMenuTitle(MeasureText(text).X + (MenuTitlePaddingX * 2));
        var isClicked = Press(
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
            state.FocusedId = id;
        }

        var isKeyPressed = Focus(id, title, out var isFocused);
        var isOpen = HandlePopup(
            id,
            isClicked || HandleListKeys(id, isKeyPressed),
            isHovered);

        NoteNeighbor(
            ref state.MenuTitles,
            id,
            isOpen);
        DrawMenuTitle(
            title,
            text,
            isOpen || isHovered);
        if (isFocused && !isOpen)
        {
            AddFocusOutline(title, UiSizes.RadiusMedium, RowFocusOffset);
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
            Checks.Fail("Ui.EndMenu was called without a Ui.BeginMenu that returned true."u8);
            return;
        }

        EndMenuItems(ref state);
    }

    public static bool BeginContextMenu()
    {
        ref var state = ref State;
        if (IsInPopup(ref state) || state.WindowIndex < 0)
        {
            Checks.Fail("Ui.BeginContextMenu goes after a widget in a window, and not in a list or a menu."u8);
            return false;
        }

        ref readonly var item = ref GetLayout(ref state).LastItem;
        if (item.Id == 0)
        {
            Checks.Fail("Ui.BeginContextMenu goes after a widget that can have focus, such as a button or a row."u8);
            return false;
        }

        PushHash(item.Id);
        var id = GetId("#context menu"u8);
        state.Ids.RemoveAt(state.Ids.Count - 1);
        var isRightClicked = state.IsRightPressed && IsHovered(item.Rectangle);
        var isKeyPressed = state.ContextMenuKeyId == item.Id;
        if (isRightClicked || isKeyPressed)
        {
            OpenContextMenu(
                ref state,
                id,
                isRightClicked ? new UiRectangle { Position = state.MousePosition } : item.Rectangle);
        }
        else if (state.OpenPopupId == id && state.IsRightPressed)
        {
            ClosePopup();
        }

        if (state.OpenPopupId != id)
        {
            if (state.FocusedId == id)
            {
                state.FocusedId = item.Id;
                state.Focusable.IsShown = true;
            }

            return false;
        }

        var isChosenWithKeys = Focus(id, out _);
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
            Checks.Fail("Ui.EndContextMenu was called without a Ui.BeginContextMenu that returned true."u8);
            return;
        }

        EndMenuItems(ref state);
    }

    public static bool MenuItem(ReadOnlySpan<byte> label)
    {
        return MenuItem(label, default);
    }

    public static bool MenuItem(ReadOnlySpan<byte> label, in UiMenuItemOptions options)
    {
        ref var state = ref State;
        if (!state.IsInMenu)
        {
            Checks.Fail("Ui.MenuItem goes between a Ui.BeginMenu or a Ui.BeginContextMenu that returned true and its end."u8);
            return false;
        }

        state.IsMenuCheckable |= options.IsCheckable || options.IsChecked;
        var labelLeft = state.Windows[PopupIndex].HasCheckColumn ? OptionLabelLeft : OptionPaddingX;
        var text = GetLabel(label);
        var shortcutWidth = options.Shortcut.IsEmpty ? 0 : ShortcutSpacing + MeasureText(options.Shortcut, UiTextStyle.Value).X;
        var labelWidth = MeasureText(text).X + shortcutWidth + OptionPaddingX;
        state.MenuLabelsWidth = Math.Max(state.MenuLabelsWidth, labelWidth);
        var width = Math.Max(state.PopupLayout.ContentWidth, labelLeft + labelWidth);
        if (!TryPlaceItem(new Vector2(width, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var isLit = false;
        var isClicked = false;
        if (!options.IsDisabled)
        {
            var id = GetId(label);
            isClicked = Press(
                id,
                item,
                out isLit,
                out _);
            if (state.FocusedId == state.OpenPopupId)
            {
                if (isLit && state.MouseMovement != Vector2.Zero)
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
        var bar = new UiWindow { IsMenuBar = true };
        _ = state.Windows.Add(bar);
        state.MenuTitles = default;
        state.IsMenuOpen = false;
        state.IsInMenu = false;
        state.IsMenuCheckable = false;
        state.MenuLabelsWidth = 0;
        state.ContextMenuAnchor = default;
    }

    private static void BeginMenuItems(ref UiState state)
    {
        state.IsInMenu = true;
        state.IsMenuCheckable = false;
        state.MenuLabelsWidth = 0;
    }

    private static void EndMenuItems(ref UiState state)
    {
        var labelLeft = state.IsMenuCheckable ? OptionLabelLeft : OptionPaddingX;
        EndPopup();
        ref var popup = ref state.Windows[PopupIndex];
        popup.HasCheckColumn = state.IsMenuCheckable;
        popup.ContentSize.X = Math.Max(popup.ContentSize.X, labelLeft + state.MenuLabelsWidth);
    }

    private static bool IsMenuBarShown()
    {
        ref var state = ref State;
        var lastFrame = state.Windows[MenuBarIndex].LastFrame;
        return lastFrame != 0 && lastFrame >= state.FrameCount - 1;
    }

    private static UiRectangle PlaceMenuTitle(float width)
    {
        ref var layout = ref GetLayout(ref State);
        var title = new UiRectangle
        {
            Position = layout.Cursor,
            Size = new Vector2(width, UiSizes.RowHeight)
        };
        layout.Cursor = layout.Cursor with { X = layout.Cursor.X + width };
        return title;
    }

    private static void OpenContextMenu(
        ref UiState state,
        uint id,
        in UiRectangle anchor)
    {
        if (state.OpenPopupId != id)
        {
            ClosePopup();
        }

        state.OpenPopupId = id;
        state.FocusedId = id;
        state.Focusable.IsShown = true;
        state.ContextMenuAnchor = anchor;
    }

    private static void OpenMenu(ref UiState state, uint id)
    {
        if (state.FocusedId == state.OpenPopupId)
        {
            state.FocusedId = id;
        }

        state.OpenPopupId = id;
        state.HighlightedId = 0;
    }

    private static void SwitchMenuWithKeys(ref UiState state)
    {
        ref readonly var titles = ref state.MenuTitles;
        var direction = state.Keys.Arrows.X;
        if (!titles.IsShown || state.Keys.Id != state.OpenPopupId || direction == 0)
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
            AddRoundRectangle(title, UiSizes.RadiusMedium, UiColors.BackgroundRaised);
        }

        AddText(title.Position + new Vector2(MenuTitlePaddingX, RowTextTop), text, UiColors.Text);
    }

    private static void DrawMenuItem(
        in UiRectangle item,
        ReadOnlySpan<byte> text,
        float labelLeft,
        in UiMenuItemOptions options,
        bool isLit)
    {
        var color = isLit ? UiColors.OnAccent : options.IsDisabled ? UiColors.TextMuted : UiColors.Text;
        var shortcutColor = isLit ? UiColors.OnAccent : options.IsDisabled ? UiColors.BorderStrong : UiColors.TextMuted;
        if (isLit)
        {
            AddRoundRectangle(item, UiSizes.RadiusMedium, UiColors.Accent);
        }

        if (options.IsChecked)
        {
            var mark = new UiRectangle
            {
                Position = item.Position + new Vector2(OptionPaddingX, OptionMarkTop),
                Size = new Vector2(UiSizes.Icon)
            };
            AddIcon(mark, UiIcon.Check, color);
        }

        AddText(item.Position + new Vector2(labelLeft, RowTextTop), text, color);
        if (!options.Shortcut.IsEmpty)
        {
            var shortcutLeft = item.Size.X - OptionPaddingX - MeasureText(options.Shortcut, UiTextStyle.Value).X;
            var shortcutTop = (UiSizes.RowHeight - UiTextStyles.GetHeight(UiTextStyle.Value)) / 2;
            AddText(
                item.Position + new Vector2(shortcutLeft, shortcutTop),
                options.Shortcut,
                UiTextStyle.Value,
                shortcutColor);
        }
    }
}
