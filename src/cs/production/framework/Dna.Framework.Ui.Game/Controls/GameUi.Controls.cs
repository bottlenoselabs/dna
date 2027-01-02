// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class GameUi
{
    private const float ControlGap = 12;
    private const float NoteGap = 16;
    private const float NoteScale = 20f / 24;
    private const float StrongBodyScale = 24f / 40;
    private const float StrongNoteScale = 20f / 40;

    public static void ReadControls<TAction>(ref InputActions<TAction> actions)
        where TAction : unmanaged, Enum
    {
        KeptControls.Read(ref actions.Table);
    }

    public static void ResetControls<TAction>(ref InputActions<TAction> actions, in InputActions<TAction> defaults)
        where TAction : unmanaged, Enum
    {
        Screen.ControlChange = default;
        actions.Table.CopyControls(defaults.Table, Ui.IsGamepadUsed);
        KeptControls.Write(actions.Table);
    }

    public static void MenuControl<TAction>(
        StringSpan label,
        ref InputActions<TAction> actions,
        TAction action,
        in GameUiMenuControlOptions options)
        where TAction : unmanaged, Enum
    {
        if (InputActions<TAction>.TryGetNumber(action, out var number))
        {
            MenuControl(
                label,
                ref actions.Table,
                number,
                options);
        }
    }

    private static void MenuControl(
        StringSpan label,
        ref InputActionTable table,
        int action,
        in GameUiMenuControlOptions options)
    {
        ref var state = ref Ui.State;
        ref var screen = ref Screen;
        var isFixed = Ui.IsGamepadUsed && !options.FixedGamepadControl.IsEmpty;
        var rowOptions = new GameUiMenuRowOptions { Hint = isFixed ? options.FixedGamepadHint : options.Hint };
        if (!TryAddRow(
            label,
            rowOptions,
            isFixed ? GameUiMenuRowKind.FixedControl : GameUiMenuRowKind.Control,
            out var row,
            out var id,
            out var isFocused,
            out var isPressed))
        {
            return;
        }

        if (IsWaitingForControl(ref state) && screen.WaitingRowId == id)
        {
            TakePressedControl(
                ref state,
                ref table,
                id,
                action,
                options);
        }
        else if (isPressed && !isFixed)
        {
            screen.WaitingRowId = id;
            screen.RefusedControl = default;
            screen.ControlChange.IsNoticeShown = false;
            TakeInput(ref state);
            WaitForControl(ref state, id);
        }

        if (IsWaitingForControl(ref state) && screen.WaitingRowId == id)
        {
            var isButtonWanted = Ui.IsGamepadUsed && !isFixed;
            screen.WaitingRow = row;
            screen.IsButtonWanted = isButtonWanted;
            AddWaitingHint(
                Ui.GetLabel(label),
                table,
                action,
                isButtonWanted);
            AddControlText(
                row,
                isButtonWanted ? "Press a button"u8 : "Press a key or mouse button"u8);
            return;
        }

        AddNotice(
            Ui.GetLabel(label),
            table,
            action,
            id,
            isFocused);
        AddControls(
            row,
            table,
            action,
            isFixed ? options.FixedGamepadControl : default);
    }

    private static bool IsWaitingForControl(ref UiState state)
    {
        return Screen.WaitingRowId != 0 && Screen.WaitingFrame >= state.FrameCount - 1 && !IsUnderDialog(ref state);
    }

    private static void WaitForControl(ref UiState state, uint id)
    {
        Screen.WaitingFrame = state.FrameCount;
        state.IsWaitingForControl = true;
        state.FocusedId = id;
        state.Focusable.IsShown = true;
    }

    private static void TakePressedControl(
        ref UiState state,
        ref InputActionTable table,
        uint id,
        int action,
        in GameUiMenuControlOptions options)
    {
        ref var screen = ref Screen;
        var control = state.PressedControl;
        var isCancelled = control.Key == Key.Escape || control.GamepadButton == GamepadButton.Menu;
        var isGamepad = control.Type == InputControlType.GamepadButton;
        var isRefused = IsReserved(control.Key) || (isGamepad && !options.FixedGamepadControl.IsEmpty);
        if (control.IsNone || (isRefused && !isCancelled))
        {
            screen.RefusedControl = control.IsNone ? screen.RefusedControl : control;
            WaitForControl(ref state, id);
            return;
        }

        screen.WaitingRowId = 0;
        TakeInput(ref state);
        state.Focusable.IsShown = true;
        if (isCancelled)
        {
            return;
        }

        screen.ControlChange = new GameUiControlChange
        {
            RowId = id,
            OtherAction = table.Change(action, control),
            IsGamepad = isGamepad,
            IsNoticeShown = true
        };
        KeptControls.Write(table);
    }

    private static bool IsReserved(Key key)
    {
        return key is Key.LeftSuper or Key.RightSuper or Key.CapsLock or Key.Grave;
    }

    private static bool IsRound(InputControl control)
    {
        return control.GamepadButton is GamepadButton.South or GamepadButton.East or GamepadButton.West or GamepadButton.North;
    }

    private static void AddWaitingHint(
        StringSpan label,
        in InputActionTable table,
        int action,
        bool isButtonWanted)
    {
        ref var screen = ref Screen;
        var hint = screen.Hint;
        var refused = screen.RefusedControl;
        hint.Clear();
        screen.IsHintNews = true;
        if (!refused.IsNone)
        {
            if (refused.Type == InputControlType.GamepadButton)
            {
                _ = hint.AppendFormat("{0} can't be changed on a gamepad."u8, label);
            }
            else
            {
                _ = hint.AppendFormat("{0} can't be used."u8, InputControlNames.Get(refused));
            }

            _ = hint.Append(isButtonWanted ? " Press another button, or Menu to cancel."u8 : " Press another key, or Esc to cancel."u8);
            return;
        }

        _ = hint.AppendFormat("Press the {0} for {1}."u8, isButtonWanted ? "button"u8 : "key or mouse button"u8, label);
        if (!table.GetControl(action, isButtonWanted, 0).IsNone)
        {
            _ = hint.Append(" It replaces "u8);
            AppendControls(
                hint,
                table,
                action,
                isButtonWanted,
                " and "u8);
            _ = hint.Append("."u8);
        }
    }

    private static void AddNotice(
        StringSpan label,
        in InputActionTable table,
        int action,
        uint id,
        bool isFocused)
    {
        ref var screen = ref Screen;
        ref readonly var change = ref screen.ControlChange;
        if (!change.IsNoticeShown || change.IsGamepad != Ui.IsGamepadUsed)
        {
            return;
        }

        if (change.RowId == id && isFocused)
        {
            screen.Hint.Clear();
            screen.IsHintNews = true;
            AppendNotice(
                screen.Hint,
                label,
                table,
                action);
        }
        else if (change.OtherAction == action)
        {
            _ = screen.OtherHint.Append(" "u8);
            AppendNotice(
                screen.OtherHint,
                label,
                table,
                action);
        }
    }

    private static void AppendNotice(
        StringBounded text,
        StringSpan label,
        in InputActionTable table,
        int action)
    {
        var isGamepad = Ui.IsGamepadUsed;
        _ = text.AppendFormat("{0} is now "u8, label);
        _ = text.Append(table.GetControl(action, isGamepad, 0).IsNone ? "not set"u8 : default);
        AppendControls(
            text,
            table,
            action,
            isGamepad,
            " or "u8);
        _ = text.Append("."u8);
    }

    private static void AppendControls(
        StringBounded text,
        in InputActionTable table,
        int action,
        bool isGamepad,
        StringSpan separator)
    {
        for (var i = 0; i < InputActionControls.CountPerDevice; i++)
        {
            var control = table.GetControl(action, isGamepad, i);
            if (!control.IsNone)
            {
                _ = text.Append(i == 0 ? default : separator);
                _ = text.Append(InputControlNames.Get(control));
            }
        }
    }

    private static void AddControls(
        in UiRectangle row,
        in InputActionTable table,
        int action,
        StringSpan fixedControl)
    {
        var right = row.Position.X + row.Size.X - RowValueRight;
        if (!fixedControl.IsEmpty)
        {
            AddControlKey(
                ref right,
                row,
                fixedControl,
                false);
            AddNote(
                right - NoteGap,
                row,
                "Fixed"u8);
            return;
        }

        var isGamepad = Ui.IsGamepadUsed;
        var first = table.GetControl(action, isGamepad, 0);
        var second = table.GetControl(action, isGamepad, 1);
        if (first.IsNone)
        {
            AddNote(right, row, "Not set"u8);
            return;
        }

        if (!second.IsNone)
        {
            AddControlKey(
                ref right,
                row,
                InputControlNames.Get(second),
                IsRound(second));
            right = AddNote(right - ControlGap, row, "or"u8) - ControlGap;
        }

        AddControlKey(
            ref right,
            row,
            InputControlNames.Get(first),
            IsRound(first));
        ref readonly var change = ref Screen.ControlChange;
        if (change.RowId != 0 && change.OtherAction == action && change.IsGamepad == isGamepad)
        {
            _ = AddRowText(
                right - NoteGap,
                row,
                "Changed"u8,
                UiTextStyle.GameTitle,
                StrongNoteScale,
                Ui.Colors.Text);
        }
    }

    private static void AddControlText(in UiRectangle row, StringSpan text)
    {
        _ = AddRowText(
            row.Position.X + row.Size.X - RowValueRight,
            row,
            text,
            UiTextStyle.GameTitle,
            StrongBodyScale,
            Ui.Colors.Text);
    }

    private static float AddNote(
        float right,
        in UiRectangle row,
        StringSpan text)
    {
        return AddRowText(
            right,
            row,
            text,
            UiTextStyle.GameBody,
            NoteScale,
            Ui.Colors.TextMuted);
    }

    private static float AddRowText(
        float right,
        in UiRectangle row,
        StringSpan text,
        UiTextStyle style,
        float scale,
        Color color)
    {
        var left = right - (Ui.MeasureText(text, style).X * scale);
        var lineHeight = UiTextStyles.GetLineHeight(style) * scale;
        AddLine(
            new Vector2(left, row.Position.Y + ((row.Size.Y - lineHeight) / 2)),
            text,
            style,
            scale,
            color);
        return left;
    }

    private static void AddControlKey(
        ref float right,
        in UiRectangle row,
        StringSpan name,
        bool isRound)
    {
        right -= GetKeyWidth(name);
        _ = AddKeyCap(
            new Vector2(right, row.Position.Y + ((row.Size.Y - KeySize) / 2)),
            name,
            isRound,
            Ui.Colors.Text);
    }

    private static void DimOtherRows(in UiRectangle waitingRow)
    {
        ref var screen = ref Screen;
        var color = ApplyOpacity(Ui.Colors.BackgroundPanel, 1 - DisabledOpacity);
        var listBottom = screen.List.Position.Y + MenuPadding + (screen.RowCount * RowHeight);
        var above = new UiRectangle
        {
            Position = screen.List.Position + new Vector2(MenuPadding),
            Size = new Vector2(waitingRow.Size.X, waitingRow.Position.Y - screen.List.Position.Y - MenuPadding)
        };
        var waitingBottom = waitingRow.Position.Y + waitingRow.Size.Y;
        var below = new UiRectangle
        {
            Position = new Vector2(waitingRow.Position.X, waitingBottom),
            Size = new Vector2(waitingRow.Size.X, listBottom - waitingBottom)
        };
        Ui.AddRectangle(above, color);
        Ui.AddRectangle(below, color);
    }
}
