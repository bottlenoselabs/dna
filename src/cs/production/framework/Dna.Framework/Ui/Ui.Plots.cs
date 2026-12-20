// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float PlotHeight = 48;
    private const float ThresholdDashLength = 4;
    private const float ThresholdGapLength = 3;
    private const float ThresholdLabelSpacing = 1;

    public static void Plot(ReadOnlySpan<byte> label, ReadOnlySpan<float> values)
    {
        Plot(
            label,
            values,
            default);
    }

    public static void Plot(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<float> values,
        in UiPlotOptions options)
    {
        var start = values.IsEmpty ? 0 : ((options.Offset % values.Length) + values.Length) % values.Length;
        Plot(
            label,
            values[start..],
            values[..start],
            options);
    }

    public static void Plot(ReadOnlySpan<byte> label, DequeFixed<float> values)
    {
        Plot(
            label,
            values,
            default);
    }

    public static void Plot(
        ReadOnlySpan<byte> label,
        DequeFixed<float> values,
        in UiPlotOptions options)
    {
        values.AsSpans(out var first, out var second);
        Plot(
            label,
            first,
            second,
            options);
    }

    public static void Plot(ReadOnlySpan<byte> label, DequeDynamic<float> values)
    {
        Plot(
            label,
            values,
            default);
    }

    public static void Plot(
        ReadOnlySpan<byte> label,
        DequeDynamic<float> values,
        in UiPlotOptions options)
    {
        values.AsSpans(out var first, out var second);
        Plot(
            label,
            first,
            second,
            options);
    }

    private static void Plot(
        ReadOnlySpan<byte> label,
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        in UiPlotOptions options)
    {
        ref var state = ref State;
        ref var layout = ref GetLayout(ref state);
        var defaultSize = new Vector2(layout.ContentWidth - layout.Indent, PlotHeight);
        var frameSize = options.Size == Vector2.Zero ? defaultSize : options.Size;
        if (!TryPlaceItem(frameSize, out var item))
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
        var plot = new UiRectangle
        {
            Position = frame.Position + new Vector2(UiSizes.BorderWidth),
            Size = frameSize - new Vector2(UiSizes.BorderWidth * 2)
        };
        var columnCount = (int)plot.Size.X;
        var rowCount = (int)plot.Size.Y;
        var hasValues = !first.IsEmpty || !second.IsEmpty;
        var hoveredValue = float.NaN;
        if (hasValues && columnCount > 0 && rowCount > 0)
        {
            hoveredValue = AddPlotValues(
                plot,
                first,
                second,
                options);
        }

        AddPlotCornerText(
            plot,
            GetLabel(label),
            UiColors.TextMuted,
            isAtTheRight: false);
        if (!float.IsNaN(hoveredValue))
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat("{0:F2}"u8, hoveredValue);
            AddPlotCornerText(
                plot,
                state.Text.AsUtf8(),
                UiColors.Text,
                isAtTheRight: true);
        }
        else
        {
            AddPlotCornerText(
                plot,
                options.Overlay,
                UiColors.Text,
                isAtTheRight: true);
        }
    }

    private static float AddPlotValues(
        in UiRectangle plot,
        ReadOnlySpan<float> first,
        ReadOnlySpan<float> second,
        in UiPlotOptions options)
    {
        ref var state = ref State;
        var columnCount = (int)plot.Size.X;
        var rowCount = (int)plot.Size.Y;
        GetPlotRange(
            first,
            second,
            options,
            out var minimum,
            out var maximum);
        var hoveredColumn = IsHovered(plot) ? (int)(state.MousePosition.X - plot.Position.X) : -1;
        var isBars = options.Kind == UiPlotKind.Bars;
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
            var top = previousRow < 0 || isBars ? row : Math.Min(row, previousRow);
            var bottom = isBars ? rowCount - 1 : previousRow < 0 ? row : Math.Max(row, previousRow);
            var line = new UiRectangle
            {
                Position = plot.Position + new Vector2(column, top),
                Size = new Vector2(1, bottom - top + 1)
            };
            AddRectangle(line, column == hoveredColumn ? UiColors.Text : UiColors.Accent);
            previousRow = row;
        }

        if (!options.ThresholdLabel.IsEmpty)
        {
            AddPlotThreshold(
                plot,
                options,
                minimum,
                maximum);
        }

        if (hoveredColumn < 0)
        {
            return float.NaN;
        }

        return GetColumnValue(
            first,
            second,
            hoveredColumn,
            columnCount,
            options.HasColumnPerValue);
    }

    private static void AddPlotThreshold(
        in UiRectangle plot,
        in UiPlotOptions options,
        float minimum,
        float maximum)
    {
        var rowCount = (int)plot.Size.Y;
        if (options.Threshold < minimum || options.Threshold > maximum)
        {
            return;
        }

        var row = GetPlotRow(
            options.Threshold,
            minimum,
            maximum,
            rowCount);
        var dashStart = 0f;
        while (dashStart < plot.Size.X)
        {
            var dash = new UiRectangle
            {
                Position = plot.Position + new Vector2(dashStart, row),
                Size = new Vector2(Math.Min(ThresholdDashLength, plot.Size.X - dashStart), 1)
            };
            AddRectangle(dash, UiColors.Warning);
            dashStart += ThresholdDashLength + ThresholdGapLength;
        }

        var size = MeasureText(options.ThresholdLabel, UiTextStyle.Value) + new Vector2(UiSizes.Space1 * 2, 0);
        var below = row + ThresholdLabelSpacing;
        var top = below + size.Y <= plot.Size.Y ? below : Math.Max(row - ThresholdLabelSpacing - size.Y, 0);
        var box = new UiRectangle
        {
            Position = plot.Position + new Vector2((plot.Size.X - size.X) / 2, top),
            Size = size
        };
        AddRectangle(box, UiColors.BackgroundViewport);
        AddText(
            box.Position + new Vector2(UiSizes.Space1, 0),
            options.ThresholdLabel,
            UiTextStyle.Value,
            UiColors.Warning);
    }

    private static void AddPlotCornerText(
        in UiRectangle plot,
        ReadOnlySpan<byte> text,
        Vector4 color,
        bool isAtTheRight)
    {
        if (text.IsEmpty)
        {
            return;
        }

        var size = MeasureText(text, UiTextStyle.Value) + new Vector2(UiSizes.Space1 * 2, 0);
        var left = isAtTheRight ? plot.Size.X - size.X : 0;
        var box = new UiRectangle
        {
            Position = plot.Position + new Vector2(left, 0),
            Size = size
        };
        AddRectangle(box, UiColors.BackgroundViewport);
        AddText(
            box.Position + new Vector2(UiSizes.Space1, 0),
            text,
            UiTextStyle.Value,
            color);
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
        if (!options.ThresholdLabel.IsEmpty)
        {
            minimum = Math.Min(minimum, options.Threshold);
            maximum = Math.Max(maximum, options.Threshold);
        }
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
