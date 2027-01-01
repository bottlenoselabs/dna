// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    private const int MaximumMarkCount = 64;
    private const float MarkNameTop = 20;
    private const float MarkNameHeight = 16;

    private static void MarkSnapshot(ref DevUiMemorySamples samples, int number)
    {
        SampleMemory(ref samples, Ui.State.Time);
        var items = samples.Items;
        ref var newest = ref items[items.Count - 1];
        StackBudgets(ref newest);
        newest.SnapshotNumber = number;
        foreach (ref var sample in items.AsSpan())
        {
            if (sample.SnapshotNumber <= number - MaximumMarkCount)
            {
                sample.SnapshotNumber = 0;
            }
        }
    }

    private static bool HasMarks(in DevUiMemorySamples samples)
    {
        return FindMark(samples, samples.Items.Count, -1) >= 0;
    }

    private static int FindMark(
        in DevUiMemorySamples samples,
        int index,
        int direction)
    {
        var next = index + direction;
        while (next >= 0 && next < samples.Items.Count && samples.Items[next].SnapshotNumber == 0)
        {
            next += direction;
        }

        return next;
    }

    private static bool IsMarkInView(
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        int mark)
    {
        return mark >= 0 && samples.Items[mark].Second >= view.StartSecond;
    }

    private static void MoveToMark(
        ref DevUiMemoryHistory view,
        in DevUiMemorySamples samples,
        int direction)
    {
        var mark = FindMark(samples, GetCursor(view, samples), direction);
        if (direction > 0 || IsMarkInView(view, samples, mark))
        {
            HoldCursor(ref view, samples, mark);
        }
    }

    private static void AddMarks(in DevUiMemoryHistory view, in DevUiMemorySamples samples)
    {
        for (var i = FindMark(samples, samples.Items.Count, -1); IsMarkInView(view, samples, i); i = FindMark(samples, i, -1))
        {
            var line = new UiRectangle
            {
                Position = new Vector2(GetMarkLeft(view, samples.Items[i].Second), view.Plot.Position.Y),
                Size = new Vector2(LineWidth, view.Plot.Size.Y)
            };
            Ui.AddRectangle(line, Ui.Colors.Text);
        }
    }

    private static float GetMarkLeft(in DevUiMemoryHistory view, int second)
    {
        var plotRight = view.Plot.Position.X + view.Plot.Size.X;
        return Math.Min(GetSampleLeft(view, second), plotRight - LineWidth);
    }

    private static void AddMarkNames(
        ref UiState state,
        in DevUiMemoryHistory view,
        in DevUiMemorySamples samples)
    {
        var plotRight = view.Plot.Position.X + view.Plot.Size.X;
        var nextNameLeft = plotRight;
        for (var i = FindMark(samples, samples.Items.Count, -1); IsMarkInView(view, samples, i); i = FindMark(samples, i, -1))
        {
            state.Text.Clear();
            _ = state.Text.AppendFormat("Snapshot {0}"u8, samples.Items[i].SnapshotNumber);
            var width = MathF.Ceiling(Ui.MeasureText(state.Text).X * CaptionScale) + (UiSizes.Space1 * 2);
            var centeredLeft = GetMarkLeft(view, samples.Items[i].Second) - MathF.Floor(width / 2);
            var left = Math.Max(Math.Min(centeredLeft, plotRight - width), view.Plot.Position.X);
            if (left + width <= nextNameLeft)
            {
                AddMarkName(new Vector2(left, view.Plot.Position.Y + MarkNameTop), width, state.Text);
                nextNameLeft = left;
            }
        }
    }

    private static void AddMarkName(
        Vector2 position,
        float width,
        StringSpan name)
    {
        var label = new UiRectangle
        {
            Position = position,
            Size = new Vector2(width, MarkNameHeight)
        };
        var options = new UiRectangleOptions
        {
            Corners = UiCorners.CreateRound(UiSizes.RadiusSmall),
            BorderWidth = UiSizes.BorderWidth,
            BorderColor = Ui.Colors.BorderStrong
        };
        var textTop = (MarkNameHeight - (UiTextStyles.LabelHeight * CaptionScale)) / 2;
        Ui.AddRectangle(label, Ui.Colors.BackgroundRaised, options);
        Ui.AddText(
            position + new Vector2(UiSizes.Space1, textTop),
            name,
            UiTextStyle.Label,
            CaptionScale,
            Ui.Colors.Text);
    }

    private static void AddLastMark(
        ref UiState state,
        ref Vector2 position,
        in DevUiMemorySamples samples,
        int cursor)
    {
        var mark = FindMark(samples, cursor + 1, -1);
        if (mark < 0)
        {
            return;
        }

        ref readonly var sample = ref samples.Items[mark];
        state.Text.Clear();
        _ = state.Text.AppendFormat("Snapshot {0} was taken at "u8, sample.SnapshotNumber);
        AppendDuration(ref state, sample.Second);
        _ = state.Text.Append("."u8);
        AddHeaderText(ref position, state.Text, UiTextStyle.Label, Ui.Colors.TextMuted);
    }
}
