// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const byte FirstAxisPart = (byte)'x';

    private static float AxisFieldGap => Sizes.Space1;

    public static bool VectorField(ReadOnlySpan<byte> label, ref Vector2 value)
    {
        return VectorField(
            label,
            ref value,
            default);
    }

    public static bool VectorField(
        ReadOnlySpan<byte> label,
        ref Vector2 value,
        in EditorUiNumberScrubberOptions options)
    {
        if (!TryPlaceTextField(Ui.GetLabel(label), out var row))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isXChanged = ScrubAxis(
            id,
            row,
            2,
            0,
            ref value.X,
            options);
        var isYChanged = ScrubAxis(
            id,
            row,
            2,
            1,
            ref value.Y,
            options);
        MarkVectorField(
            id,
            row,
            2);
        return isXChanged || isYChanged;
    }

    public static bool VectorField(ReadOnlySpan<byte> label, ref Vector3 value)
    {
        return VectorField(
            label,
            ref value,
            default);
    }

    public static bool VectorField(
        ReadOnlySpan<byte> label,
        ref Vector3 value,
        in EditorUiNumberScrubberOptions options)
    {
        if (!TryPlaceTextField(Ui.GetLabel(label), out var row))
        {
            return false;
        }

        var id = Ui.GetId(label);
        var isXChanged = ScrubAxis(
            id,
            row,
            3,
            0,
            ref value.X,
            options);
        var isYChanged = ScrubAxis(
            id,
            row,
            3,
            1,
            ref value.Y,
            options);
        var isZChanged = ScrubAxis(
            id,
            row,
            3,
            2,
            ref value.Z,
            options);
        MarkVectorField(
            id,
            row,
            3);
        return isXChanged || isYChanged || isZChanged;
    }

    private static bool ScrubAxis(
        uint id,
        in UiRectangle row,
        int axisCount,
        int axis,
        ref float value,
        in EditorUiNumberScrubberOptions options)
    {
        var width = (row.Size.X - (AxisFieldGap * (axisCount - 1))) / axisCount;
        var field = new UiRectangle
        {
            Position = row.Position + new Vector2(axis * (width + AxisFieldGap), 0),
            Size = new Vector2(width, Sizes.RowHeight)
        };
        return ScrubField(
            Ui.GetPartId(id, (byte)(FirstAxisPart + axis)),
            field,
            ref value,
            options,
            false,
            axis);
    }

    private static void MarkVectorField(
        uint id,
        in UiRectangle row,
        int axisCount)
    {
        ref var state = ref State;
        ref var ui = ref Ui.State;
        ref var item = ref GetLayout(ref state).LastItem;
        var isFocused = false;
        for (var axis = 0; axis < axisCount; axis++)
        {
            isFocused |= ui.FocusedId == Ui.GetPartId(id, (byte)(FirstAxisPart + axis));
        }

        var right = item.Rectangle.Position.X + item.Rectangle.Size.X;
        item.Rectangle = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(right - row.Position.X, Sizes.RowHeight)
        };
        item.IsFocused = isFocused;
    }

    private static void DrawAxisLetter(in UiRectangle grip, int axis)
    {
        var letter = "XYZ"u8.Slice(axis, 1);
        var color = axis == 0 ? Ui.Colors.AxisX : axis == 1 ? Ui.Colors.AxisY : Ui.Colors.AxisZ;
        var position = new Vector2(grip.Position.X + ((grip.Size.X - Ui.MeasureText(letter).X) / 2), grip.Position.Y + RowTextTop);
        Ui.AddText(position, letter, color);
    }
}
