// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Ui
{
    private const float PlotHeight = 40;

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
        var text = GetLabel(label);
        var frameSize = options.Size == Vector2.Zero ? new Vector2(SliderWidth, PlotHeight) : options.Size;
        var itemSize = new Vector2(frameSize.X + LabelSpacing + MeasureText(text).X, Math.Max(frameSize.Y, FrameHeight));
        if (!TryPlaceItem(itemSize, out var item))
        {
            return;
        }

        var frame = new UiRectangle
        {
            Position = item.Position,
            Size = frameSize
        };
        AddRectangle(frame, UiColors.Frame);
        AddText(item.Position + new Vector2(frameSize.X + LabelSpacing, FramePaddingY), text, UiColors.Text);
        var plot = new UiRectangle
        {
            Position = frame.Position + new Vector2(FramePaddingX, FramePaddingY),
            Size = frameSize - new Vector2(FramePaddingX * 2, FramePaddingY * 2)
        };
        var columnCount = (int)plot.Size.X;
        var rowCount = (int)plot.Size.Y;
        if (values.IsEmpty || columnCount <= 0 || rowCount <= 0)
        {
            return;
        }

        GetPlotRange(
            values,
            options,
            out var minimum,
            out var maximum);
        var hoveredColumn = IsHovered(plot) ? (int)(_mousePosition.X - plot.Position.X) : -1;
        var previousRow = -1;
        for (var column = 0; column < columnCount; column++)
        {
            var value = SamplePlot(
                values,
                options.Offset,
                column,
                columnCount);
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
            AddRectangle(line, column == hoveredColumn ? UiColors.PlotLineHovered : UiColors.PlotLine);
            previousRow = row;
        }

        if (hoveredColumn >= 0)
        {
            var hoveredValue = SamplePlot(
                values,
                options.Offset,
                hoveredColumn,
                columnCount);
            _text.Clear();
            _ = _text.AppendFormat("{0:F2}"u8, hoveredValue);
            AddText(plot.Position, _text.AsUtf8(), UiColors.Text);
        }
    }

    private static void GetPlotRange(
        ReadOnlySpan<float> values,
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

    private static float SamplePlot(
        ReadOnlySpan<float> values,
        int offset,
        int column,
        int columnCount)
    {
        var count = values.Length;
        var position = columnCount > 1 ? (float)column * (count - 1) / (columnCount - 1) : 0;
        var first = (int)position;
        var second = Math.Min(first + 1, count - 1);
        var start = ((offset % count) + count) % count;
        var firstValue = values[(start + first) % count];
        var secondValue = values[(start + second) % count];
        var between = position - first;
        return between > 0 ? firstValue + ((secondValue - firstValue) * between) : firstValue;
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
