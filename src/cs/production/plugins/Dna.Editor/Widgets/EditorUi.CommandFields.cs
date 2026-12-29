// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    public static EditorUiCommandKey CommandField(
        StringSpan label,
        [EndsRef] ref StringBounded text,
        in EditorUiTextFieldOptions options)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        if (!text.IsAlive)
        {
            Checks.Fail("EditorUi.CommandField was given a StringBounded that isn't alive."u8);
            return EditorUiCommandKey.None;
        }

        if (!TryPlaceTextField(Ui.GetLabel(label), GetTextFieldHeight(options), out var field))
        {
            return EditorUiCommandKey.None;
        }

        var id = Ui.GetId(label);
        _ = EditTextBox(
            id,
            field,
            GetTextArea(field, options),
            ref text,
            options,
            out var isFocused);
        if (!isFocused)
        {
            return EditorUiCommandKey.None;
        }

        var isMultiline = IsMultiline(options);
        ui.CommandFieldId = isMultiline ? 0 : id;
        ui.HasCommandText = !text.AsUtf8().IsEmpty;
        var key = GetCommandKey(id, isMultiline);
        if (key != EditorUiCommandKey.None && !isMultiline)
        {
            state.SelectionId = 0;
            Ui.SetWidgetNumbers(id, new Vector2(text.Capacity, 0));
        }

        return key;
    }

    private static EditorUiCommandKey GetCommandKey(uint id, bool isMultiline)
    {
        ref var ui = ref Ui.State;
        ref readonly var keys = ref ui.Keys;
        if (keys.Id != id)
        {
            return EditorUiCommandKey.None;
        }

        if (keys.IsEnterPressed)
        {
            return EditorUiCommandKey.Enter;
        }

        if (isMultiline)
        {
            return EditorUiCommandKey.None;
        }

        if (keys.IsTabPressed)
        {
            return EditorUiCommandKey.Tab;
        }

        if (keys.Arrows.Y != 0)
        {
            return keys.Arrows.Y < 0 ? EditorUiCommandKey.Up : EditorUiCommandKey.Down;
        }

        return EditorUiCommandKey.None;
    }
}
