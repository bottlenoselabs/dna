// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const int MostSuggestions = 8;
    private const float SuggestionDetailGap = UiSizes.Space4;

    public static bool BeginAutocomplete(ReadOnlySpan<byte> label, ReadOnlySpan<byte> value)
    {
        ref var state = ref State;
        if (IsInPopup(ref state))
        {
            Checks.Fail("Ui.BeginAutocomplete was called before Ui.EndAutocomplete: an autocomplete can't be inside a list."u8);
            return false;
        }

        if (!TryPlaceTextField(GetLabel(label), out var field))
        {
            return false;
        }

        var id = GetId(label);
        var isOwner = TakeAutocompleteText(
            ref state,
            id,
            field,
            value);
        if (!isOwner)
        {
            state.ShownText.Clear();
            _ = state.ShownText.Append(value);
        }

        var isTextChanged = EditTextBox(
            id,
            field,
            GetTextArea(field, UiIcon.None),
            ref isOwner ? ref state.AutocompleteText : ref state.ShownText,
            default,
            out var isFocused);
        if (!isOwner)
        {
            return false;
        }

        var isOpening = state.OpenPopupId != id && (isTextChanged || (state.Keys.Id == id && state.Keys.Arrows.Y > 0));
        HandleSuggestionKeys(
            ref state,
            id,
            isTextChanged);
        if (!HandlePopup(
            id,
            isOpening,
            IsHovered(field)))
        {
            state.AutocompleteId = isFocused ? id : 0;
            return false;
        }

        state.SuggestionCount = 0;
        BeginPopup(id, field);
        return true;
    }

    public static bool AutocompleteOption(ReadOnlySpan<byte> label)
    {
        return AutocompleteOption(label, default);
    }

    public static bool AutocompleteOption(ReadOnlySpan<byte> label, ReadOnlySpan<byte> detail)
    {
        ref var state = ref State;
        if (!IsInPopup(ref state))
        {
            Checks.Fail("Ui.AutocompleteOption goes between a Ui.BeginAutocomplete that returned true and Ui.EndAutocomplete."u8);
            return false;
        }

        var text = GetLabel(label);
        var typed = state.AutocompleteText.AsUtf8();
        var isMatch = StringUtf8.ContainsIgnoringCase(text, typed) || StringUtf8.ContainsIgnoringCase(detail, typed);
        if (!isMatch || state.SuggestionCount == MostSuggestions)
        {
            return false;
        }

        state.SuggestionCount++;
        var detailWidth = detail.IsEmpty ? 0 : SuggestionDetailGap + MeasureText(detail, UiTextStyle.Value).X;
        var width = Math.Max(state.PopupLayout.ContentWidth, (OptionPaddingX * 2) + MeasureText(text).X + detailWidth);
        if (!TryPlaceItem(new Vector2(width, UiSizes.RowHeight), out var item))
        {
            return false;
        }

        var id = GetId(label);
        var isChosen = Press(
            id,
            item,
            out var isLit,
            out _);
        if (state.FocusedId == state.OpenPopupId)
        {
            isLit = Highlight(
                id,
                item,
                true);
            isChosen |= isLit && state.IsHighlightedChosen;
        }

        DrawSuggestion(
            item,
            text,
            detail,
            isLit);
        if (isChosen)
        {
            state.AutocompleteText.Clear();
            _ = state.AutocompleteText.Append(text);
            SelectAllText(
                ref state,
                state.OpenPopupId,
                state.AutocompleteText.AsUtf8().Length);
            ClosePopup();
        }

        return isChosen;
    }

    public static void EndAutocomplete()
    {
        ref var state = ref State;
        if (!IsInPopup(ref state))
        {
            Checks.Fail("Ui.EndAutocomplete was called without a Ui.BeginAutocomplete that returned true."u8);
            return;
        }

        if (state.SuggestionCount == 0 && TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, UiSizes.RowHeight), out var item))
        {
            AddText(item.Position + new Vector2(OptionPaddingX, RowTextTop), "No matches"u8, UiColors.TextMuted);
        }

        EndPopup();
    }

    private static bool TakeAutocompleteText(
        ref UiState state,
        uint id,
        in UiRectangle field,
        ReadOnlySpan<byte> value)
    {
        if (state.AutocompleteId == id)
        {
            return true;
        }

        var isPressed = state.IsPressed && IsHovered(field);
        if (!isPressed && state.FocusedId != id)
        {
            return false;
        }

        state.AutocompleteId = id;
        state.AutocompleteText.Clear();
        _ = state.AutocompleteText.Append(value);
        if (!isPressed)
        {
            SelectAllText(
                ref state,
                id,
                state.AutocompleteText.AsUtf8().Length);
        }

        return true;
    }

    private static void HandleSuggestionKeys(
        ref UiState state,
        uint id,
        bool isTextChanged)
    {
        if (state.OpenPopupId != id)
        {
            return;
        }

        ref readonly var keys = ref state.Keys;
        var isOwnKeys = keys.Id == id;
        if (isTextChanged || !state.Options.IsShown)
        {
            state.HighlightedId = 0;
        }

        if (isOwnKeys && keys.Arrows.Y != 0)
        {
            state.HighlightedId = GetHighlightedIdAfterKeys(ref state);
            state.IsScrollingToHighlighted = true;
        }

        state.IsHighlightedChosen = isOwnKeys && keys.IsEnterPressed;
    }

    private static void DrawSuggestion(
        in UiRectangle item,
        ReadOnlySpan<byte> text,
        ReadOnlySpan<byte> detail,
        bool isLit)
    {
        if (isLit)
        {
            AddRoundRectangle(item, UiSizes.RadiusMedium, UiColors.Accent);
        }

        AddText(item.Position + new Vector2(OptionPaddingX, RowTextTop), text, isLit ? UiColors.OnAccent : UiColors.Text);
        if (!detail.IsEmpty)
        {
            var detailLeft = item.Size.X - OptionPaddingX - MeasureText(detail, UiTextStyle.Value).X;
            AddText(
                item.Position + new Vector2(detailLeft, RowTextTop),
                detail,
                UiTextStyle.Value,
                isLit ? UiColors.OnAccent : UiColors.TextMuted);
        }
    }
}
