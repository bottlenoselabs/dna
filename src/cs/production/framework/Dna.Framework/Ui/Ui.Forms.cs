// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float FormLabelWidth = 72;
    private const float FormLabelGap = UiSizes.Space1;
    private const float FormSmallestControlWidth = 120;

    private static ReadOnlySpan<byte> Ellipsis => "…"u8;

    public static void BeginForm()
    {
        BeginForm(default);
    }

    public static void BeginForm(in UiFormOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("Ui.BeginForm goes between a Ui.BeginWindow that returned true and Ui.EndWindow."u8);
            return;
        }

        if (IsInPopup(ref state))
        {
            Checks.Fail("Ui.BeginForm was called before Ui.EndDropdown: a form can't be inside a dropdown's list."u8);
            return;
        }

        ref var layout = ref state.WindowLayout;
        if (layout.IsInForm)
        {
            Checks.Fail("Ui.BeginForm was called again before Ui.EndForm: a form can't be inside a form."u8);
            return;
        }

        layout.IsInForm = true;
        layout.FormLabelWidth = options.LabelWidth > 0 ? options.LabelWidth : FormLabelWidth;
    }

    public static void EndForm()
    {
        ref var state = ref State;
        if (!state.WindowLayout.IsInForm)
        {
            Checks.Fail("Ui.EndForm was called without a Ui.BeginForm."u8);
            return;
        }

        if (IsInPopup(ref state))
        {
            Checks.Fail("Ui.EndForm was called before Ui.EndDropdown."u8);
            return;
        }

        state.WindowLayout.IsInForm = false;
    }

    public static void Field(ReadOnlySpan<byte> label, ReadOnlySpan<byte> value)
    {
        ref var state = ref State;
        if (!GetLayout(ref state).IsInForm)
        {
            Checks.Fail("Ui.Field goes between Ui.BeginForm and Ui.EndForm."u8);
            return;
        }

        var controlLeft = GetLayout(ref state).FormLabelWidth + FormLabelGap;
        var valueWidth = MeasureText(value, UiTextStyle.Value).X;
        if (!TryPlaceItem(new Vector2(controlLeft + valueWidth, UiSizes.RowHeight), out var row))
        {
            return;
        }

        AddFormLabel(row.Position, GetLabel(label));
        AddText(
            row.Position + new Vector2(controlLeft, RowTextTop),
            value,
            UiTextStyle.Value,
            UiColors.Text);
        var shownValue = new UiRectangle
        {
            Position = row.Position + new Vector2(controlLeft, 0),
            Size = new Vector2(valueWidth, UiSizes.RowHeight)
        };
        GetLayout(ref state).LastItem.Rectangle = shownValue;
    }

    public static void Field(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<byte> template,
        in StringFormatValue value0)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0);
        Field(label, state.Text.AsUtf8());
    }

    private static float GetControlColumnLeft()
    {
        ref var layout = ref GetLayout(ref State);
        return layout.IsInForm && !layout.IsSameLine ? layout.FormLabelWidth + FormLabelGap : 0;
    }

    private static bool TryPlaceLabeledControl(
        ReadOnlySpan<byte> label,
        float controlWidth,
        out UiRectangle control)
    {
        ref var layout = ref GetLayout(ref State);
        return layout.IsInForm ? TryPlaceField(label, out control) : TryPlaceControlBeforeItsLabel(label, controlWidth, out control);
    }

    private static bool TryPlaceControlBeforeItsLabel(
        ReadOnlySpan<byte> label,
        float controlWidth,
        out UiRectangle control)
    {
        var labelLeft = controlWidth + LabelSpacing;
        if (!TryPlaceItem(new Vector2(labelLeft + MeasureText(label).X, UiSizes.RowHeight), out var row))
        {
            control = default;
            return false;
        }

        control = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(controlWidth, UiSizes.RowHeight)
        };
        AddText(row.Position + new Vector2(labelLeft, RowTextTop), label, UiColors.Text);
        return true;
    }

    private static bool TryPlaceField(ReadOnlySpan<byte> label, out UiRectangle control)
    {
        ref var layout = ref GetLayout(ref State);
        var controlLeft = layout.FormLabelWidth + FormLabelGap;
        if (!TryPlaceItem(new Vector2(controlLeft + FormSmallestControlWidth, UiSizes.RowHeight), out var row))
        {
            control = default;
            return false;
        }

        AddFormLabel(row.Position, label);
        var formRight = layout.ContentTopLeft.X + layout.ContentWidth;
        var left = row.Position.X + controlLeft;
        control = new UiRectangle
        {
            Position = new Vector2(left, row.Position.Y),
            Size = new Vector2(Math.Max(FormSmallestControlWidth, formRight - left), UiSizes.RowHeight)
        };
        layout.IsRowFull = true;
        return true;
    }

    private static void AddFormLabel(Vector2 position, ReadOnlySpan<byte> label)
    {
        var column = new UiRectangle
        {
            Position = position,
            Size = new Vector2(GetLayout(ref State).FormLabelWidth, UiSizes.RowHeight)
        };
        var textPosition = position + new Vector2(0, RowTextTop);
        if (MeasureText(label).X <= column.Size.X)
        {
            AddText(textPosition, label, UiColors.TextMuted);
            return;
        }

        var startLength = UiFont.CountBytesThatFit(
            label,
            UiTextStyle.Label,
            column.Size.X - MeasureText(Ellipsis).X,
            out var startWidth);
        AddText(textPosition, label[..startLength], UiColors.TextMuted);
        AddText(textPosition + new Vector2(startWidth, 0), Ellipsis, UiColors.TextMuted);
        ShowTooltip(
            GetId(label),
            column,
            label,
            IsHovered(column),
            false);
    }
}
