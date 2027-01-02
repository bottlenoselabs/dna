// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Studio;

internal static class MemoryPanel
{
    private const float NumberColumnWidth = 72;
    private const float BytesColumnWidth = 88;
    private const float BytesAndPercentColumnWidth = 136;
    private const float PlotHeadroom = 1.15f;
    private const long Percent = 100;
    private const long TenPercent = 10;

    private static Vector2 MemoryPlotSize => new(256, 48);

    private static StudioUiListBoxOptions AllocatorListOptions => new() { RowCount = 8 };

    private static StudioUiPanelOptions SubsectionOptions => new()
    {
        IsCollapsible = true,
        IsPadded = true
    };

    public static void Show(ref GameMetrics metrics, in GameRun run)
    {
        if (!run.IsRunning)
        {
            StudioUi.Text("Start a game with Play to see its memory."u8);
            return;
        }

        if (!metrics.HasData)
        {
            WaitingText.Show(run, "Waiting for memory statistics..."u8);
            return;
        }

        ShowBudgets(metrics);
        if (StudioUi.BeginPanel("ALLOCATORS"u8, SubsectionOptions))
        {
            ShowAllocators(ref metrics);
            StudioUi.EndPanel();
        }
    }

    private static void ShowBudgets(in GameMetrics metrics)
    {
        var budgets = metrics.Budgets.AsSpan();
        var allocated = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        metrics.Label.Clear();
        GameMetricsFunctions.AppendBytes(metrics.Label, allocated);
        _ = metrics.Label.Append(" of "u8);
        GameMetricsFunctions.AppendBytes(metrics.Label, metrics.MemorySize);
        if (metrics.IsMemoryStruggling)
        {
            _ = metrics.Label.Append(", over a budget"u8);
        }

        StudioUi.Text(metrics.Label);
        ShowMemoryBudget(metrics);
        ShowMemoryPlot(metrics, allocated);
        StudioUi.BeginTable();
        StudioUi.TableColumn("BUDGET"u8);
        StudioUi.TableColumnNumber("LIMIT"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("USED"u8, BytesAndPercentColumnWidth);
        StudioUi.TableColumnNumber("LEFT"u8, BytesAndPercentColumnWidth);
        StudioUi.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < budgets.Length; i++)
        {
            ref readonly var budget = ref budgets[i];
            StudioUi.TableRow();
            StudioUi.TableCell("{0}"u8, budget.Name);
            ShowBytes(metrics.Label, budget.Limit);
            ShowBytesOfLimit(
                metrics.Label,
                budget.Allocated,
                budget.Limit);
            ShowBytesLeft(
                metrics.Label,
                budget.Limit - budget.Allocated,
                budget.Limit);
            ShowBytes(metrics.Label, budget.Peak);
            if (budget.OverCount > 0)
            {
                StudioUi.TableCell("{0}"u8, budget.OverCount);
            }
            else
            {
                StudioUi.TableCell(default);
            }
        }

        StudioUi.EndTable();
    }

    private static void ShowMemoryBudget(in GameMetrics metrics)
    {
        var size = metrics.MemorySize;
        var given = metrics.MemoryGivenBytes;
        var isOver = given > size;
        metrics.Label.Clear();
        _ = metrics.Label.Append("Budget "u8);
        GameMetricsFunctions.AppendBytes(metrics.Label, size);
        _ = metrics.Label.Append(": "u8);
        GameMetricsFunctions.AppendBytes(metrics.Label, given);
        _ = metrics.Label.Append(" given out, "u8);
        GameMetricsFunctions.AppendBytes(metrics.Label, isOver ? given - size : size - given);
        _ = metrics.Label.Append(isOver ? " over"u8 : " left"u8);
        StudioUi.Text(metrics.Label);
    }

    private static void ShowMemoryPlot(in GameMetrics metrics, long allocated)
    {
        var history = metrics.MemoryMegabytes.AsSpan();
        if (history.IsEmpty)
        {
            return;
        }

        metrics.Label.Clear();
        _ = metrics.Label.AppendFormat("{0:F1} MB"u8, (float)allocated / GameMetricsFunctions.Megabyte);
        var maximumBytes = Math.Max(metrics.MemorySize, metrics.MemoryGivenBytes);
        var plotOptions = new StudioUiPlotOptions
        {
            Minimum = 0,
            Maximum = (float)Math.Max(1, maximumBytes) * PlotHeadroom / GameMetricsFunctions.Megabyte,
            Size = MemoryPlotSize,
            HasColumnPerValue = true,
            Overlay = metrics.Label,
            Threshold = (float)metrics.MemorySize / GameMetricsFunctions.Megabyte,
            ThresholdLabel = metrics.MemorySize > 0 ? "Budget"u8 : default
        };
        StudioUi.Plot(
            "Memory used"u8,
            history,
            plotOptions);
    }

    private static void ShowAllocators(ref GameMetrics metrics)
    {
        var allocators = metrics.Allocators.AsSpan();
        if (allocators.IsEmpty)
        {
            return;
        }

        var selected = -1;
        StudioUi.BeginForm();
        if (StudioUi.BeginListBox("Allocator"u8, AllocatorListOptions))
        {
            for (var i = 0; i < allocators.Length; i++)
            {
                ref readonly var allocator = ref allocators[i];
                if (ShowAllocatorRow(ref metrics, allocator))
                {
                    metrics.SelectedAllocator = allocator.Id;
                }

                selected = allocator.Id == metrics.SelectedAllocator ? i : selected;
            }

            StudioUi.EndListBox();
        }

        if (selected >= 0)
        {
            ShowAllocator(metrics.Label, allocators[selected]);
        }

        StudioUi.EndForm();
    }

    private static bool ShowAllocatorRow(ref GameMetrics metrics, in GameMetricsAllocator allocator)
    {
        var name = Memory.LocalStack.CreateStringBounded(StringInline.MaximumLength);
        _ = name.AppendFormat("{0}"u8, allocator.Name);
        metrics.Label.Clear();
        GameMetricsFunctions.AppendBytes(metrics.Label, allocator.Allocated);
        var rowOptions = new StudioUiListBoxRowOptions { Trailing = metrics.Label };
        Ui.PushId((int)allocator.Id);
        var isChosen = StudioUi.ListBoxRow(
            name,
            allocator.Id == metrics.SelectedAllocator,
            rowOptions);
        Ui.PopId();
        name.Destroy();
        return isChosen;
    }

    private static void ShowAllocator(StringBounded label, in GameMetricsAllocator allocator)
    {
        StudioUi.Field("Budget"u8, "{0}"u8, allocator.Budget);
        ShowBytesField(
            label,
            "Used"u8,
            allocator.Allocated);
        ShowBytesField(
            label,
            "Peak"u8,
            allocator.Peak);
        ShowBytesField(
            label,
            "Capacity"u8,
            allocator.Capacity);
        StudioUi.Field("Blocks"u8, "{0}"u8, allocator.Live);
        StudioUi.Field("Allocations"u8, "{0}"u8, allocator.Allocations);
        StudioUi.Field("Frees"u8, "{0}"u8, allocator.Frees);
    }

    private static void ShowBytesField(
        StringBounded buffer,
        StringSpan label,
        long bytes)
    {
        buffer.Clear();
        GameMetricsFunctions.AppendBytes(buffer, bytes);
        StudioUi.Field(label, buffer);
    }

    private static void ShowBytesLeft(
        StringBounded label,
        long bytes,
        long limit)
    {
        if (bytes < 0)
        {
            StudioUi.TableCell(default);
            return;
        }

        ShowBytesOfLimit(
            label,
            bytes,
            limit);
    }

    private static void ShowBytesOfLimit(
        StringBounded label,
        long bytes,
        long limit)
    {
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, bytes);
        if (limit > 0)
        {
            var percent = ((bytes * Percent) + (limit / 2)) / limit;
            _ = label.Append(percent < TenPercent ? "    "u8 : percent < Percent ? "   "u8 : "  "u8);
            _ = label.AppendFormat("{0}%"u8, percent);
        }

        StudioUi.TableCell(label);
    }

    private static void ShowBytes(StringBounded label, long bytes)
    {
        label.Clear();
        GameMetricsFunctions.AppendBytes(label, bytes);
        StudioUi.TableCell(label);
    }
}
