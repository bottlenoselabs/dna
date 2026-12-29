// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor.Widgets;

public static partial class EditorUi
{
    private const float FormLabelWidth = 72;
    private const float FormSmallestControlWidth = 120;

    private static StringSpan Ellipsis => "…"u8;

    public static void BeginForm()
    {
        BeginForm(default);
    }

    public static void BeginForm(in EditorUiFormOptions options)
    {
        ref var state = ref State;
        if (state.WindowIndex < 0)
        {
            Checks.Fail("EditorUi.BeginForm goes between an EditorUi.BeginWindow that returned true and EditorUi.EndWindow."u8);
            return;
        }

        if (IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.BeginForm was called before EditorUi.EndDropdown: a form can't be inside a dropdown's list."u8);
            return;
        }

        ref var layout = ref state.WindowLayout;
        if (layout.IsInForm)
        {
            Checks.Fail("EditorUi.BeginForm was called again before EditorUi.EndForm: a form can't be inside a form."u8);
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
            Checks.Fail("EditorUi.EndForm was called without an EditorUi.BeginForm."u8);
            return;
        }

        if (IsInPopup(ref state))
        {
            Checks.Fail("EditorUi.EndForm was called before EditorUi.EndDropdown."u8);
            return;
        }

        state.WindowLayout.IsInForm = false;
    }

    public static void Field(StringSpan label, StringSpan value)
    {
        ref var state = ref State;
        if (!GetLayout(ref state).IsInForm)
        {
            Checks.Fail("EditorUi.Field goes between EditorUi.BeginForm and EditorUi.EndForm."u8);
            return;
        }

        var controlLeft = GetLayout(ref state).FormLabelWidth + Sizes.LabelGap;
        var valueWidth = Ui.MeasureText(value, UiTextStyle.Value).X;
        if (!TryPlaceItem(new Vector2(controlLeft + valueWidth, Sizes.RowHeight), out var row))
        {
            return;
        }

        AddFormLabel(row.Position, Ui.GetLabel(label));
        Ui.AddText(
            row.Position + new Vector2(controlLeft, RowTextTop),
            value,
            UiTextStyle.Value,
            Ui.Colors.Text);
        var shownValue = new UiRectangle
        {
            Position = row.Position + new Vector2(controlLeft, 0),
            Size = new Vector2(valueWidth, Sizes.RowHeight)
        };
        GetLayout(ref state).LastItem.Rectangle = shownValue;
    }

    public static void Field(
        StringSpan label,
        StringSpan template,
        in StringFormatValue value0)
    {
        ref var state = ref State;
        state.Text.Clear();
        _ = state.Text.AppendFormat(template, value0);
        Field(label, state.Text);
    }

    private static float GetControlColumnLeft()
    {
        ref var layout = ref GetLayout(ref State);
        return layout.IsInForm && !layout.IsSameLine ? layout.FormLabelWidth + Sizes.LabelGap : 0;
    }

    private static bool TryPlaceLabeledControl(
        StringSpan label,
        float controlWidth,
        out UiRectangle control)
    {
        ref var layout = ref GetLayout(ref State);
        return layout.IsInForm ? TryPlaceField(label, out control) : TryPlaceControlBeforeItsLabel(label, controlWidth, out control);
    }

    private static bool TryPlaceControlBeforeItsLabel(
        StringSpan label,
        float controlWidth,
        out UiRectangle control)
    {
        var labelLeft = controlWidth + Sizes.LabelGap;
        if (!TryPlaceItem(new Vector2(labelLeft + Ui.MeasureText(label).X, Sizes.RowHeight), out var row))
        {
            control = default;
            return false;
        }

        control = new UiRectangle
        {
            Position = row.Position,
            Size = new Vector2(controlWidth, Sizes.RowHeight)
        };
        Ui.AddText(row.Position + new Vector2(labelLeft, RowTextTop), label, Ui.Colors.Text);
        return true;
    }

    private static bool TryPlaceField(StringSpan label, out UiRectangle control)
    {
        return TryPlaceField(
            label,
            Sizes.RowHeight,
            out control);
    }

    private static bool TryPlaceField(
        StringSpan label,
        float height,
        out UiRectangle control)
    {
        ref var layout = ref GetLayout(ref State);
        var controlLeft = layout.FormLabelWidth + Sizes.LabelGap;
        if (!TryPlaceItem(new Vector2(controlLeft + FormSmallestControlWidth, height), out var row))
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
            Size = new Vector2(Math.Max(FormSmallestControlWidth, formRight - left), height)
        };
        layout.IsRowFull = true;
        return true;
    }

    private static void AddFormLabel(Vector2 position, StringSpan label)
    {
        var column = new UiRectangle
        {
            Position = position,
            Size = new Vector2(GetLayout(ref State).FormLabelWidth, Sizes.RowHeight)
        };
        var textPosition = position + new Vector2(0, RowTextTop);
        if (Ui.MeasureText(label).X <= column.Size.X)
        {
            Ui.AddText(textPosition, label, Ui.Colors.TextMuted);
            return;
        }

        var startLength = Ui.CountBytesThatFit(
            label,
            UiTextStyle.Label,
            column.Size.X - Ui.MeasureText(Ellipsis).X,
            out var startWidth);
        Ui.AddText(textPosition, label.AsUtf8()[..startLength], Ui.Colors.TextMuted);
        Ui.AddText(textPosition + new Vector2(startWidth, 0), Ellipsis, Ui.Colors.TextMuted);
        ShowTooltip(
            Ui.GetId(label),
            column,
            label,
            Ui.IsHovered(column),
            false);
    }
}
