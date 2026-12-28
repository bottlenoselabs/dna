// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float DropdownWidth = 120;

    private static float DropdownValueLeft => Sizes.Space2;

    private static float DropdownArrowRight => Sizes.Space1;

    private static float DropdownArrowTop => (Sizes.RowHeight - Sizes.Chevron) / 2;

    private static float OptionPaddingX => Sizes.Space2;

    private static float OptionMarkTop => (Sizes.RowHeight - Sizes.Icon) / 2;

    private static float OptionLabelLeft => OptionPaddingX + Sizes.Icon + Sizes.Space2;

    public static bool BeginDropdown(ReadOnlySpan<byte> label, ReadOnlySpan<byte> value)
    {
        ref var state = ref State;
        if (IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.BeginDropdown was called before EditorUi.EndDropdown: a dropdown can't be inside a dropdown's list."u8);
            return false;
        }

        if (!TryPlaceLabeledControl(Ui.GetLabel(label), DropdownWidth, out var button))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isClicked = Ui.Press(
            id,
            button,
            out var isHovered,
            out var isHeld);
        var isKeyPressed = Focus(id, button, out var isFocused);
        DrawDropdownButton(button, value, isHovered || isHeld);
        if (isFocused)
        {
            AddFocusOutline(button, Sizes.RadiusMedium, ControlFocusOffset);
        }

        var isOpenedOrClosed = isClicked || HandleListKeys(id, isKeyPressed);
        if (!HandlePopup(
            id,
            isOpenedOrClosed,
            isHovered))
        {
            return false;
        }

        BeginPopup(id, button);
        return true;
    }

    public static bool DropdownOption(ReadOnlySpan<byte> label, bool isCurrent)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (!IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.DropdownOption goes between an EditorUi.BeginDropdown that returned true and EditorUi.EndDropdown."u8);
            return false;
        }

        var text = Ui.GetLabel(label);
        var width = Math.Max(state.PopupLayout.ContentWidth, OptionLabelLeft + Ui.MeasureText(text).X + OptionPaddingX);
        if (!TryPlaceItem(new Vector2(width, Sizes.RowHeight), out var item))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isClicked = Ui.Press(
            id,
            item,
            out var isLit,
            out _);
        if (ui.FocusedId == state.OpenPopupId)
        {
            isLit = Highlight(id, item, isCurrent);
            isClicked |= isLit && state.IsHighlightedChosen;
        }

        var color = isLit ? Ui.Colors.OnAccent : Ui.Colors.Text;
        if (isLit)
        {
            AddRoundRectangle(item, Sizes.RadiusMedium, Ui.Colors.Accent);
        }

        if (isCurrent)
        {
            var mark = new UiRectangle
            {
                Position = item.Position + new Vector2(OptionPaddingX, OptionMarkTop),
                Size = new Vector2(Sizes.Icon)
            };
            Ui.AddIcon(mark, UiIcon.Check, color);
        }

        Ui.AddText(item.Position + new Vector2(OptionLabelLeft, RowTextTop), text, color);
        if (isClicked)
        {
            ClosePopup();
        }

        return isClicked;
    }

    public static void EndDropdown()
    {
        if (!IsInPopup(ref State))
        {
            Checks.Fail("EditorUi.EndDropdown was called without an EditorUi.BeginDropdown that returned true."u8);
            return;
        }

        EndPopup();
    }

    private static bool HandleListKeys(uint id, bool isKeyPressed)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        ref readonly var keys = ref ui.Keys;
        if (keys.Id != id)
        {
            return false;
        }

        if (state.OpenPopupId != id)
        {
            return isKeyPressed || keys.Arrows.Y > 0;
        }

        if (!state.Options.IsShown)
        {
            state.HighlightedId = 0;
        }

        state.HighlightedId = GetHighlightedIdAfterKeys(ref state);
        state.IsScrollingToHighlighted = true;
        state.IsHighlightedChosen = isKeyPressed;
        return isKeyPressed && state.HighlightedId == 0;
    }

    private static uint GetHighlightedIdAfterKeys(ref EditorUiState state)
    {
        ref var ui = ref Ui.State;
        ref readonly var keys = ref ui.Keys;
        ref readonly var options = ref state.Options;
        var isDown = keys.Arrows.Y > 0;
        var isUp = keys.Arrows.Y < 0;
        var isNoneHighlighted = state.HighlightedId == 0;
        if (keys.IsEndPressed || (isUp && isNoneHighlighted))
        {
            return options.LastId;
        }

        if (keys.IsHomePressed || (isDown && isNoneHighlighted))
        {
            return options.FirstId;
        }

        if (isDown && options.AfterId != 0)
        {
            return options.AfterId;
        }

        if (isUp && options.BeforeId != 0)
        {
            return options.BeforeId;
        }

        return state.HighlightedId;
    }

    private static bool Highlight(
        uint id,
        in UiRectangle item,
        bool isCurrent)
    {
        ref var state = ref State;
        if (state.HighlightedId == 0 && isCurrent)
        {
            state.HighlightedId = id;
            state.IsScrollingToHighlighted = true;
        }

        var isHighlighted = state.HighlightedId == id;
        Ui.NoteNeighbor(
            ref state.Options,
            id,
            isHighlighted);
        ref var list = ref state.Windows[PopupIndex];
        if (isHighlighted && state.IsScrollingToHighlighted && !list.IsHidden)
        {
            ScrollTo(ref list, item);
            state.IsScrollingToHighlighted = false;
        }

        return isHighlighted;
    }

    private static void DrawDropdownButton(
        in UiRectangle button,
        ReadOnlySpan<byte> value,
        bool isLit)
    {
        var arrowLeft = button.Size.X - DropdownArrowRight - Sizes.Chevron;
        var valueArea = new UiRectangle
        {
            Position = button.Position,
            Size = new Vector2(arrowLeft - Sizes.Space1, Sizes.RowHeight)
        };
        var arrow = new UiRectangle
        {
            Position = button.Position + new Vector2(arrowLeft, DropdownArrowTop),
            Size = new Vector2(Sizes.Chevron)
        };
        AddBorderedRectangle(
            button,
            Sizes.RadiusMedium,
            isLit ? Ui.Colors.Divider : Ui.Colors.BackgroundRaised,
            Ui.Colors.BorderStrong);
        Ui.PushClip(valueArea);
        Ui.AddText(button.Position + new Vector2(DropdownValueLeft, RowTextTop), value, Ui.Colors.Text);
        Ui.PopClip();
        Ui.AddIcon(arrow, UiIcon.ChevronDown, Ui.Colors.Text);
    }
}
