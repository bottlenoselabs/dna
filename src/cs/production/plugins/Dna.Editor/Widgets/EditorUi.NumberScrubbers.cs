// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float GripDotSize = 2;
    private const float GripDotSpacing = 4;
    private const int GripColumnCount = 2;
    private const int GripRowCount = 3;
    private const int NumberTextCapacity = 64;
    private const int MostDecimals = 9;
    private const byte GripPart = (byte)'g';
    private const float FasterDragFactor = 10;
    private const float SlowerDragFactor = 0.1f;
    private const int NoAxis = -1;

    private static float GripWidth => Sizes.Space4;

    public static bool NumberScrubber(StringSpan label, ref float value)
    {
        return NumberScrubber(
            label,
            ref value,
            default);
    }

    public static bool NumberScrubber(
        StringSpan label,
        ref float value,
        in EditorUiNumberScrubberOptions options)
    {
        return Scrub(
            label,
            ref value,
            options,
            false);
    }

    public static bool NumberScrubber(StringSpan label, ref int value)
    {
        return NumberScrubber(
            label,
            ref value,
            default);
    }

    public static bool NumberScrubber(
        StringSpan label,
        ref int value,
        in EditorUiNumberScrubberOptions options)
    {
        var number = (float)value;
        var isChanged = Scrub(
            label,
            ref number,
            options,
            true);
        value = isChanged ? (int)number : value;
        return isChanged;
    }

    private static bool Scrub(
        StringSpan label,
        ref float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        if (!TryPlaceTextField(Ui.GetLabel(label), out var field))
        {
            return false;
        }

        return ScrubField(
            Ui.GetId(label),
            field,
            ref value,
            options,
            isWhole,
            NoAxis);
    }

    private static bool ScrubField(
        uint id,
        in UiRectangle field,
        ref float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole,
        int axis)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        var oldValue = value;
        var grip = new UiRectangle
        {
            Position = field.Position,
            Size = new Vector2(GripWidth, Sizes.RowHeight)
        };
        var isGripHovered = DragNumber(
            ref state,
            Ui.GetPartId(id, GripPart),
            grip,
            ref value,
            options,
            isWhole);
        var isOwner = TakeNumberText(
            ref state,
            id,
            field,
            value,
            options,
            isWhole);
        if (!isOwner)
        {
            WriteNumber(
                ref state.ShownText,
                value,
                options,
                isWhole);
        }

        var unitWidth = options.Unit.IsEmpty ? 0 : Ui.MeasureText(options.Unit).X + TextFieldIconGap;
        var textArea = new UiRectangle
        {
            Position = field.Position + new Vector2(GripWidth, 0),
            Size = new Vector2(Math.Max(field.Size.X - GripWidth - TextFieldPaddingX - unitWidth, 0), Sizes.RowHeight)
        };
        _ = EditTextBox(
            id,
            field,
            textArea,
            ref isOwner ? ref state.NumberText : ref state.ShownText,
            default,
            out var isFocused);
        if (isOwner)
        {
            UseNumberText(
                ref state,
                id,
                isFocused,
                ref value,
                options,
                isWhole);
        }

        if (axis == NoAxis)
        {
            DrawGrip(grip, isGripHovered || ui.HeldId == Ui.GetPartId(id, GripPart));
        }
        else
        {
            DrawAxisLetter(grip, axis);
        }

        if (!options.Unit.IsEmpty)
        {
            var unitPosition = new Vector2(field.Position.X + field.Size.X - TextFieldPaddingX - Ui.MeasureText(options.Unit).X, field.Position.Y + RowTextTop);
            Ui.AddText(unitPosition, options.Unit, Ui.Colors.TextMuted);
        }

        return value != oldValue;
    }

    private static bool DragNumber(
        ref EditorUiState state,
        uint gripId,
        in UiRectangle grip,
        ref float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        ref var ui = ref Ui.State;
        _ = PressControl(
            gripId,
            grip,
            out var isHovered,
            out var isHeld);
        if (isHeld && ui.IsPressed)
        {
            state.ScrubbedValue = value;
        }
        else if (isHeld && ui.IsMouseDown && ui.MouseMovement.X != 0)
        {
            var factor = ui.IsLeftShiftDown || ui.IsRightShiftDown ? FasterDragFactor : ui.IsLeftAltDown || ui.IsRightAltDown ? SlowerDragFactor : 1;
            var scrubbed = state.ScrubbedValue + (ui.MouseMovement.X * GetStep(options) * factor);
            state.ScrubbedValue = Limit(scrubbed, options);
            value = RoundNumber(state.ScrubbedValue, options, isWhole);
        }

        return isHovered;
    }

    private static bool TakeNumberText(
        ref EditorUiState state,
        uint id,
        in UiRectangle field,
        float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        var isOwner = OwnNumberText(
            ref state,
            id,
            field,
            out var isNew);
        if (!isNew)
        {
            return isOwner;
        }

        WriteNumber(
            ref state.NumberText,
            value,
            options,
            isWhole);
        SelectNewNumberText(ref state, id);
        return true;
    }

    private static bool OwnNumberText(
        ref EditorUiState state,
        uint id,
        in UiRectangle field,
        out bool isNew)
    {
        ref var ui = ref Ui.State;
        isNew = false;
        if (IsReadOnly)
        {
            return false;
        }

        if (state.NumberTextId == id)
        {
            state.IsNumberTextShown = true;
            return true;
        }

        var isPressed = ui.IsPressed && Ui.IsHovered(field);
        if (state.NumberTextId != 0 || (!isPressed && ui.FocusedId != id))
        {
            return false;
        }

        state.NumberTextId = id;
        state.IsNumberTextShown = true;
        ui.IsTypingCancelled = false;
        isNew = true;
        return true;
    }

    private static void SelectNewNumberText(ref EditorUiState state, uint id)
    {
        ref var ui = ref Ui.State;
        if (ui.FocusedId == id)
        {
            SelectAllText(
                ref state,
                id,
                state.NumberText.AsUtf8().Length);
        }
    }

    private static void UseNumberText(
        ref EditorUiState state,
        uint id,
        bool isFocused,
        ref float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        ref var ui = ref Ui.State;
        ref readonly var keys = ref ui.Keys;
        var isOwnKeys = keys.Id == id;
        var isCommitted = !isFocused || (isOwnKeys && (keys.IsEnterPressed || keys.Arrows.Y != 0));
        if (!isCommitted)
        {
            return;
        }

        if (!ui.IsTypingCancelled && Strings.ReadFloat(state.NumberText.AsUtf8(), out var typed))
        {
            value = RoundNumber(Limit(typed, options), options, isWhole);
        }

        ui.IsTypingCancelled = false;
        if (!isFocused)
        {
            state.NumberTextId = 0;
            return;
        }

        var stepped = value - (keys.Arrows.Y * GetStep(options));
        value = RoundNumber(Limit(stepped, options), options, isWhole);
        WriteNumber(
            ref state.NumberText,
            value,
            options,
            isWhole);
        SelectAllText(
            ref state,
            id,
            state.NumberText.AsUtf8().Length);
    }

    private static void WriteNumber(
        ref StringBounded text,
        float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        text.Clear();
        if (isWhole)
        {
            _ = text.Append((int)MathF.Round(value));
            return;
        }

        Span<byte> format = stackalloc byte[2];
        format[0] = (byte)'F';
        format[1] = (byte)('0' + Math.Clamp(options.Precision, 0, MostDecimals));
        _ = text.Append(value, format);
    }

    private static float GetStep(in EditorUiNumberScrubberOptions options)
    {
        return options.Step > 0 ? options.Step : 1;
    }

    private static float Limit(float value, in EditorUiNumberScrubberOptions options)
    {
        return options.Minimum < options.Maximum ? Math.Clamp(value, options.Minimum, options.Maximum) : value;
    }

    private static float RoundNumber(
        float value,
        in EditorUiNumberScrubberOptions options,
        bool isWhole)
    {
        if (isWhole)
        {
            return MathF.Round(value);
        }

        var scale = 1f;
        for (var i = 0; i < Math.Clamp(options.Precision, 0, MostDecimals); i++)
        {
            scale *= 10;
        }

        return MathF.Round(value * scale) / scale;
    }

    private static void DrawGrip(in UiRectangle grip, bool isHovered)
    {
        var color = isHovered ? Ui.Colors.Text : Ui.Colors.TextMuted;
        var dotsSize = new Vector2(
            ((GripColumnCount - 1) * GripDotSpacing) + GripDotSize,
            ((GripRowCount - 1) * GripDotSpacing) + GripDotSize);
        var topLeft = grip.Position + ((grip.Size - dotsSize) / 2);
        for (var row = 0; row < GripRowCount; row++)
        {
            for (var column = 0; column < GripColumnCount; column++)
            {
                var dot = new UiRectangle
                {
                    Position = topLeft + new Vector2(column * GripDotSpacing, row * GripDotSpacing),
                    Size = new Vector2(GripDotSize)
                };
                Ui.AddRectangle(dot, color);
            }
        }
    }
}
