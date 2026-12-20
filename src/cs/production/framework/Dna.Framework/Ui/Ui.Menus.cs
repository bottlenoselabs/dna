// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MenuBarIndex = 1;
    private const float MenuBarHeight = UiSizes.HeaderHeight;
    private const float MenuTitleTop = (MenuBarHeight - UiSizes.RowHeight) / 2;
    private const float MenuTitlePaddingX = UiSizes.Space2;
    private const float ShortcutSpacing = UiSizes.Space4 + UiSizes.Space2;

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
        return true;
    }

    public static void EndMenu()
    {
        ref var state = ref State;
        if (!IsInPopup(ref state) || state.OuterWindowIndex != MenuBarIndex)
        {
            Checks.Fail("Ui.EndMenu was called without a Ui.BeginMenu that returned true."u8);
            return;
        }

        EndPopup();
    }

    public static bool MenuItem(ReadOnlySpan<byte> label)
    {
        return MenuItem(label, default);
    }

    public static bool MenuItem(ReadOnlySpan<byte> label, in UiMenuItemOptions options)
    {
        ref var state = ref State;
        if (!IsInPopup(ref state) || state.OuterWindowIndex != MenuBarIndex)
        {
            Checks.Fail("Ui.MenuItem goes between a Ui.BeginMenu that returned true and Ui.EndMenu."u8);
            return false;
        }

        var text = GetLabel(label);
        var shortcutWidth = options.Shortcut.IsEmpty ? 0 : ShortcutSpacing + MeasureText(options.Shortcut, UiTextStyle.Value).X;
        var width = Math.Max(state.PopupLayout.ContentWidth, OptionLabelLeft + MeasureText(text).X + shortcutWidth + OptionPaddingX);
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

        AddText(item.Position + new Vector2(OptionLabelLeft, RowTextTop), text, color);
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
