// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float PlotHeight = 48;

    public static void PlotLines(ReadOnlySpan<byte> label, ReadOnlySpan<float> values)
    {
        PlotLines(
            label,
            values,
            default);
    }

    public static void PlotLines(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<float> values,
        in UiPlotOptions options)
    {
        var start = values.IsEmpty ? 0 : ((options.Offset % values.Length) + values.Length) % values.Length;
        PlotLines(
            label,
            values[start..],
            values[..start],
            options);
    }

    public static void PlotLines(ReadOnlySpan<byte> label, DequeFixed<float> values)
    {
        PlotLines(
            label,
            values,
            default);
    }

    public static void PlotLines(
        ReadOnlySpan<byte> label,
        DequeFixed<float> values,
        in UiPlotOptions options)
    {
        values.AsSpans(out var first, out var second);
        PlotLines(
            label,
            first,
            second,
            options);
    }

    public static void PlotLines(ReadOnlySpan<byte> label, DequeDynamic<float> values)
    {
        PlotLines(
            label,
            values,
            default);
    }

    public static void PlotLines(
        ReadOnlySpan<byte> label,
        DequeDynamic<float> values,
        in UiPlotOptions options)
    {
        values.AsSpans(out var first, out var second);
        PlotLines(
            label,
            first,
            second,
            options);
    }

    private static void PlotLines(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        in UiPlotOptions options)
    {
        ref var state = ref State;
        var text = GetLabel(label);
        var frameSize = options.Size == Vector2.Zero ? new Vector2(SliderWidth, PlotHeight) : options.Size;
        var itemSize = new Vector2(frameSize.X + LabelSpacing + MeasureText(text).X, Math.Max(frameSize.Y, UiSizes.RowHeight));
        if (!TryPlaceItem(itemSize, out var item))
        {
            return;
        }

        var frame = new UiRectangle
        {
            Position = item.Position,
            Size = frameSize
        };
        AddBorderedRectangle(
            frame,
            UiSizes.RadiusSmall,
            UiColors.BackgroundViewport,
            UiColors.Divider);
        AddText(item.Position + new Vector2(frameSize.X + LabelSpacing, RowTextTop), text, UiColors.Text);
        var plot = new UiRectangle
        {
            Position = frame.Position + new Vector2(UiSizes.BorderWidth),
            Size = frameSize - new Vector2(UiSizes.BorderWidth * 2)
        };
        var columnCount = (int)plot.Size.X;
        var rowCount = (int)plot.Size.Y;
        if ((first.IsEmpty && second.IsEmpty) || columnCount <= 0 || rowCount <= 0)
        {
            return;
        }

        GetPlotRange(
            first,
            second,
            options,
            out var minimum,
            out var maximum);
        var hoveredColumn = IsHovered(plot) ? (int)(state.MousePosition.X - plot.Position.X) : -1;
        var previousRow = -1;
        for (var column = 0; column < columnCount; column++)
        {
            var value = GetColumnValue(
                first,
                second,
                column,
                columnCount,
                options.HasColumnPerValue);
            if (float.IsNaN(value))
            {
                previousRow = -1;
                continue;
            }

            var row = GetPlotRow(
                value,
                minimum,
                maximum,
                rowCount);
            var top = previousRow < 0 ? row : Math.Min(row, previousRow);
            var bottom = previousRow < 0 ? row : Math.Max(row, previousRow);
            var line = new UiRectangle
            {
                Position = plot.Position + new Vector2(column, top),
                Size = new Vector2(1, bottom - top + 1)
            };
            AddRectangle(line, column == hoveredColumn ? UiColors.Text : UiColors.Accent);
            previousRow = row;
        }

        if (hoveredColumn < 0)
        {
            return;
        }

        var hoveredValue = GetColumnValue(
            first,
            second,
            hoveredColumn,
            columnCount,
            options.HasColumnPerValue);
        if (float.IsNaN(hoveredValue))
        {
            return;
        }

        state.Text.Clear();
        _ = state.Text.AppendFormat("{0:F2}"u8, hoveredValue);
        AddText(
            plot.Position + new Vector2(UiSizes.Space1, 0),
            state.Text.AsUtf8(),
            UiTextStyle.Value,
            UiColors.Text);
    }

    private static void GetPlotRange(
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        in UiPlotOptions options,
        out float minimum,
        out float maximum)
    {
        if (options.Minimum != options.Maximum)
        {
            minimum = options.Minimum;
            maximum = options.Maximum;
            return;
        }

        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        WidenPlotRange(first, ref minimum, ref maximum);
        WidenPlotRange(second, ref minimum, ref maximum);
    }

    private static void WidenPlotRange(
        ReadOnlySpan<float> values,
        ref float minimum,
        ref float maximum)
    {
        foreach (var value in values)
        {
            if (value < minimum)
            {
                minimum = value;
            }

            if (value > maximum)
            {
                maximum = value;
            }
        }
    }

    private static float GetColumnValue(
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        int column,
        int columnCount,
        bool hasColumnPerValue)
    {
        if (!hasColumnPerValue)
        {
            return SamplePlot(
                first,
                second,
                column,
                columnCount);
        }

        var count = first.Length + second.Length;
        var emptyColumnCount = columnCount - count;
        var index = column - emptyColumnCount;
        return index < 0 ? float.NaN : GetPlotValue(first, second, index);
    }

    private static float SamplePlot(
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        int column,
        int columnCount)
    {
        var count = first.Length + second.Length;
        var position = columnCount > 1 ? (float)column * (count - 1) / (columnCount - 1) : 0;
        var before = (int)position;
        var after = Math.Min(before + 1, count - 1);
        var beforeValue = GetPlotValue(first, second, before);
        var afterValue = GetPlotValue(first, second, after);
        var between = position - before;
        return between > 0 ? beforeValue + ((afterValue - beforeValue) * between) : beforeValue;
    }

    private static float GetPlotValue(
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        int index)
    {
        return index < first.Length ? first[index] : second[index - first.Length];
    }

    private static int GetPlotRow(
        float value,
        float minimum,
        float maximum,
        int rowCount)
    {
        var range = maximum - minimum;
        var height = range > 0 ? Math.Clamp((value - minimum) / range, 0, 1) : 0.5f;
        var rowFromBottom = (int)MathF.Round(height * (rowCount - 1));
        return rowCount - 1 - rowFromBottom;
    }
}
