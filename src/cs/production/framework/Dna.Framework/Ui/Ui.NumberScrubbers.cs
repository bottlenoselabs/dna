// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float GripWidth = UiSizes.Space4;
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

    public static bool NumberScrubber(ReadOnlySpan<byte> label, ref float value)
    {
        return NumberScrubber(
            label,
            ref value,
            default);
    }

    public static bool NumberScrubber(
        ReadOnlySpan<byte> label,
        ref float value,
        in UiNumberScrubberOptions options)
    {
        return Scrub(
            label,
            ref value,
            options,
            false);
    }

    public static bool NumberScrubber(ReadOnlySpan<byte> label, ref int value)
    {
        return NumberScrubber(
            label,
            ref value,
            default);
    }

    public static bool NumberScrubber(
        ReadOnlySpan<byte> label,
        ref int value,
        in UiNumberScrubberOptions options)
    {
        var number = (float)value;
        var isChanged = Scrub(
            label,
            ref number,
            options,
            true);
        value = (int)number;
        return isChanged;
    }

    private static bool Scrub(
        ReadOnlySpan<byte> label,
        ref float value,
        in UiNumberScrubberOptions options,
        bool isWhole)
    {
        if (!TryPlaceTextField(GetLabel(label), out var field))
        {
            return false;
        }

        return ScrubField(
            GetId(label),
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
        in UiNumberScrubberOptions options,
        bool isWhole,
        int axis)
    {
        ref var state = ref State;
        var oldValue = value;
        var grip = new UiRectangle
        {
            Position = field.Position,
            Size = new Vector2(GripWidth, UiSizes.RowHeight)
        };
        var isGripHovered = DragNumber(
            ref state,
            GetPartId(id, GripPart),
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
                ref state.NumberShown,
                value,
                options,
                isWhole);
        }

        var unitWidth = options.Unit.IsEmpty ? 0 : MeasureText(options.Unit).X + TextFieldIconGap;
        var textArea = new UiRectangle
        {
            Position = field.Position + new Vector2(GripWidth, 0),
            Size = new Vector2(Math.Max(field.Size.X - GripWidth - TextFieldPaddingX - unitWidth, 0), UiSizes.RowHeight)
        };
        _ = EditTextBox(
            id,
            field,
            textArea,
            ref isOwner ? ref state.NumberText : ref state.NumberShown,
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
            DrawGrip(grip, isGripHovered || state.HeldId == GetPartId(id, GripPart));
        }
        else
        {
            DrawAxisLetter(grip, axis);
        }

        if (!options.Unit.IsEmpty)
        {
            var unitPosition = new Vector2(field.Position.X + field.Size.X - TextFieldPaddingX - MeasureText(options.Unit).X, field.Position.Y + RowTextTop);
            AddText(unitPosition, options.Unit, UiColors.TextMuted);
        }

        return value != oldValue;
    }

    private static bool DragNumber(
        ref UiState state,
        uint gripId,
        in UiRectangle grip,
        ref float value,
        in UiNumberScrubberOptions options,
        bool isWhole)
    {
        _ = Press(
            gripId,
            grip,
            out var isHovered,
            out var isHeld);
        if (isHeld && state.IsPressed)
        {
            state.ScrubbedValue = value;
        }
        else if (isHeld && state.IsMouseDown && state.MouseMovement.X != 0)
        {
            var factor = state.IsLeftShiftDown || state.IsRightShiftDown ? FasterDragFactor : state.IsLeftAltDown || state.IsRightAltDown ? SlowerDragFactor : 1;
            var scrubbed = state.ScrubbedValue + (state.MouseMovement.X * GetStep(options) * factor);
            state.ScrubbedValue = Limit(scrubbed, options);
            value = RoundNumber(state.ScrubbedValue, options, isWhole);
        }

        return isHovered;
    }

    private static bool TakeNumberText(
        ref UiState state,
        uint id,
        in UiRectangle field,
        float value,
        in UiNumberScrubberOptions options,
        bool isWhole)
    {
        if (state.NumberTextId == id)
        {
            state.IsNumberTextShown = true;
            return true;
        }

        var isPressed = state.IsPressed && IsHovered(field);
        if (state.NumberTextId != 0 || (!isPressed && state.FocusedId != id))
        {
            return false;
        }

        state.NumberTextId = id;
        state.IsNumberTextShown = true;
        state.IsTypingCancelled = false;
        WriteNumber(
            ref state.NumberText,
            value,
            options,
            isWhole);
        if (!isPressed)
        {
            SelectAllOfNumber(ref state, id);
        }

        return true;
    }

    private static void UseNumberText(
        ref UiState state,
        uint id,
        bool isFocused,
        ref float value,
        in UiNumberScrubberOptions options,
        bool isWhole)
    {
        ref readonly var keys = ref state.Keys;
        var isOwnKeys = keys.Id == id;
        var isCommitted = !isFocused || (isOwnKeys && (keys.IsEnterPressed || keys.Arrows.Y != 0));
        if (!isCommitted)
        {
            return;
        }

        if (!state.IsTypingCancelled && StringUtf8.ReadFloat(state.NumberText.AsUtf8(), out var typed))
        {
            value = RoundNumber(Limit(typed, options), options, isWhole);
        }

        state.IsTypingCancelled = false;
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
        SelectAllOfNumber(ref state, id);
    }

    private static void SelectAllOfNumber(ref UiState state, uint id)
    {
        state.SelectionId = id;
        state.SelectionAnchor = 0;
        SetWidgetNumbers(id, new Vector2(state.NumberText.AsUtf8().Length, 0));
    }

    private static void WriteNumber(
        ref StringFixed text,
        float value,
        in UiNumberScrubberOptions options,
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

    private static float GetStep(in UiNumberScrubberOptions options)
    {
        return options.Step > 0 ? options.Step : 1;
    }

    private static float Limit(float value, in UiNumberScrubberOptions options)
    {
        return options.Minimum < options.Maximum ? Math.Clamp(value, options.Minimum, options.Maximum) : value;
    }

    private static float RoundNumber(
        float value,
        in UiNumberScrubberOptions options,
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
        var color = isHovered ? UiColors.Text : UiColors.TextMuted;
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
                AddRectangle(dot, color);
            }
        }
    }
}
