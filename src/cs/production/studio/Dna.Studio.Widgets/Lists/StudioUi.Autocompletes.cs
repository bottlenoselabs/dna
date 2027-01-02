// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio.Widgets;

public static partial class StudioUi
{
    private const int MostSuggestions = 8;

    private static float SuggestionDetailGap => Sizes.Space4;

    public static bool BeginAutocomplete(StringSpan label, StringSpan value)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (IsInPopup(ref state))
        {
            Checks.Fail("StudioUi.BeginAutocomplete was called before StudioUi.EndAutocomplete: an autocomplete can't be inside a list."u8);
            return false;
        }

        if (!TryPlaceTextField(Ui.GetLabel(label), out var field))
        {
            return false;
        }

        var id = Ui.GetId(label);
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
            GetTextArea(field, default),
            ref isOwner ? ref state.AutocompleteText : ref state.ShownText,
            default,
            out var isFocused);
        if (!isOwner)
        {
            return false;
        }

        var isOpening = state.OpenPopupId != id && (isTextChanged || (ui.Keys.Id == id && ui.Keys.Arrows.Y > 0));
        HandleSuggestionKeys(
            ref state,
            id,
            isTextChanged);
        if (!HandlePopup(
            id,
            isOpening,
            Ui.IsHovered(field)))
        {
            state.AutocompleteId = isFocused ? id : 0;
            return false;
        }

        state.SuggestionCount = 0;
        BeginPopup(id, field);
        return true;
    }

    public static bool AutocompleteOption(StringSpan label)
    {
        return AutocompleteOption(label, default);
    }

    public static bool AutocompleteOption(StringSpan label, StringSpan detail)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (!IsInPopup(ref state))
        {
            Checks.Fail("StudioUi.AutocompleteOption goes between an StudioUi.BeginAutocomplete that returned true and StudioUi.EndAutocomplete."u8);
            return false;
        }

        var text = Ui.GetLabel(label);
        var typed = state.AutocompleteText.AsUtf8();
        var isMatch = Utf8.ContainsIgnoringCase(text.AsUtf8(), typed) || Utf8.ContainsIgnoringCase(detail.AsUtf8(), typed);
        if (!isMatch || state.SuggestionCount == MostSuggestions)
        {
            return false;
        }

        state.SuggestionCount++;
        var detailWidth = detail.IsEmpty ? 0 : SuggestionDetailGap + Ui.MeasureText(detail, UiTextStyle.Value).X;
        var width = Math.Max(state.PopupLayout.ContentWidth, (OptionPaddingX * 2) + Ui.MeasureText(text).X + detailWidth);
        if (!TryPlaceItem(new Vector2(width, Sizes.RowHeight), out var item))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isChosen = Ui.Press(
            id,
            item,
            out var isLit,
            out _);
        if (ui.FocusedId == state.OpenPopupId)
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
            Checks.Fail("StudioUi.EndAutocomplete was called without an StudioUi.BeginAutocomplete that returned true."u8);
            return;
        }

        if (state.SuggestionCount == 0 && TryPlaceItem(new Vector2(state.PopupLayout.ContentWidth, Sizes.RowHeight), out var item))
        {
            Ui.AddText(item.Position + new Vector2(OptionPaddingX, RowTextTop), "No matches"u8, Ui.Colors.TextMuted);
        }

        EndPopup();
    }

    private static bool TakeAutocompleteText(
        ref StudioUiState state,
        uint id,
        in UiRectangle field,
        StringSpan value)
    {
        ref var ui = ref Ui.State;
        if (IsReadOnly)
        {
            return false;
        }

        if (state.AutocompleteId == id)
        {
            return true;
        }

        var isPressed = ui.IsPressed && Ui.IsHovered(field);
        if (!isPressed && ui.FocusedId != id)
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
        ref StudioUiState state,
        uint id,
        bool isTextChanged)
    {
        ref var ui = ref Ui.State;
        if (state.OpenPopupId != id)
        {
            return;
        }

        ref readonly var keys = ref ui.Keys;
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
        StringSpan text,
        StringSpan detail,
        bool isLit)
    {
        if (isLit)
        {
            AddRoundRectangle(item, Sizes.RadiusMedium, Ui.Colors.Accent);
        }

        Ui.AddText(item.Position + new Vector2(OptionPaddingX, RowTextTop), text, isLit ? Ui.Colors.OnAccent : Ui.Colors.Text);
        if (!detail.IsEmpty)
        {
            var detailLeft = item.Size.X - OptionPaddingX - Ui.MeasureText(detail, UiTextStyle.Value).X;
            Ui.AddText(
                item.Position + new Vector2(detailLeft, RowTextTop),
                detail,
                UiTextStyle.Value,
                isLit ? Ui.Colors.OnAccent : Ui.Colors.TextMuted);
        }
    }
}
