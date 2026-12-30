// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumAllocatorCount = 64;
    private const float BytesColumnWidth = 88;
    private const float BytesAndPercentColumnWidth = 136;
    private const long Percent = 100;
    private const long TenPercent = 10;
    private const long Kilobyte = 1024;
    private const long Megabyte = 1024 * Kilobyte;
    private const long Gigabyte = 1024 * Megabyte;

    private static readonly Vector2 MemoryPlotSize = new(256, 48);
    private static readonly StudioUiListBoxOptions AllocatorListOptions = new() { RowCount = 8 };

    private static void ShowMemory()
    {
        ShowBudgets();
        if (StudioUi.BeginPanel("ALLOCATORS"u8, SubsectionOptions))
        {
            ShowAllocators();
            StudioUi.EndPanel();
        }
    }

    private static void ShowBudgets()
    {
        var budgets = Memory.Budgets;
        var allocated = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        State.Label.Clear();
        AppendBytes(allocated);
        _ = State.Label.Append(" of "u8);
        AppendBytes(Memory.Size);
        _ = State.Label.Append(Memory.IsStruggling ? ", over a budget"u8 : default);
        StudioUi.Text(State.Label);
        ShowMemoryBudget();
        ShowMemoryPlot();
        StudioUi.BeginTable();
        StudioUi.TableColumn("BUDGET"u8);
        StudioUi.TableColumnNumber("LIMIT"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("USED"u8, BytesAndPercentColumnWidth);
        StudioUi.TableColumnNumber("LEFT"u8, BytesAndPercentColumnWidth);
        StudioUi.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        StudioUi.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            StudioUi.TableRow();
            StudioUi.TableCell("{0}"u8, budget.Name);
            ShowBytes(budget.Limit);
            ShowBytesOfLimit(budget.Allocated, budget.Limit);
            ShowBytesLeft(budget.Limit - budget.Allocated, budget.Limit);
            ShowBytes(budget.Peak);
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

    private static void AddMemoryUsed()
    {
        var budgets = Memory.Budgets;
        var allocated = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        if (State.MemoryMegabytes.IsFull)
        {
            _ = State.MemoryMegabytes.Dequeue();
        }

        _ = State.MemoryMegabytes.Enqueue((float)allocated / Megabyte);
    }

    private static void ShowMemoryPlot()
    {
        if (State.MemoryMegabytes.Count == 0)
        {
            return;
        }

        State.Label.Clear();
        AppendBytes((long)(State.MemoryMegabytes.PeekBack() * Megabyte));
        var plotOptions = new StudioUiPlotOptions
        {
            Minimum = 0,
            Maximum = (float)Math.Max(Memory.Size, Memory.GivenBudgetBytes) * PlotHeadroom / Megabyte,
            Size = MemoryPlotSize,
            HasColumnPerValue = true,
            Overlay = State.Label,
            Threshold = (float)Memory.Size / Megabyte,
            ThresholdLabel = "Budget"u8
        };
        StudioUi.Plot(
            "Memory used"u8,
            State.MemoryMegabytes,
            plotOptions);
    }

    private static void ShowMemoryBudget()
    {
        var size = Memory.Size;
        var given = Memory.GivenBudgetBytes;
        var isOver = given > size;
        State.Label.Clear();
        _ = State.Label.Append("Budget "u8);
        AppendBytes(size);
        _ = State.Label.Append(": "u8);
        AppendBytes(given);
        _ = State.Label.Append(" given out, "u8);
        AppendBytes(isOver ? given - size : size - given);
        _ = State.Label.Append(isOver ? " over"u8 : " left"u8);
        StudioUi.Text(State.Label);
    }

    private static void ShowBytesLeft(long bytes, long limit)
    {
        if (bytes < 0)
        {
            StudioUi.TableCell(default);
            return;
        }

        ShowBytesOfLimit(bytes, limit);
    }

    private static void ShowBytesOfLimit(long bytes, long limit)
    {
        State.Label.Clear();
        AppendBytes(bytes);
        if (limit > 0)
        {
            var percent = ((bytes * Percent) + (limit / 2)) / limit;
            _ = State.Label.Append(percent < TenPercent ? "    "u8 : percent < Percent ? "   "u8 : "  "u8);
            _ = State.Label.AppendFormat("{0}%"u8, percent);
        }

        StudioUi.TableCell(State.Label);
    }

    private static void ShowAllocators()
    {
        var allocators = State.Allocators.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(allocators);
        var selected = -1;
        StudioUi.BeginForm();
        if (StudioUi.BeginListBox("Allocator"u8, AllocatorListOptions))
        {
            for (var i = 0; i < count; i++)
            {
                ref readonly var allocator = ref allocators[i];
                if (ShowAllocatorRow(allocator))
                {
                    State.SelectedAllocator = allocator.Id;
                }

                selected = allocator.Id == State.SelectedAllocator ? i : selected;
            }

            StudioUi.EndListBox();
        }

        if (selected >= 0)
        {
            ShowAllocator(allocators[selected]);
        }

        StudioUi.EndForm();
        var hidden = Memory.AllocatorCount - count;
        if (hidden > 0)
        {
            StudioUi.Text("and {0} more"u8, hidden);
        }
    }

    private static bool ShowAllocatorRow(in MemoryAllocatorStatistics allocator)
    {
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0}"u8, allocator.Name);
        State.Label.Clear();
        AppendBytes(allocator.AllocatedBytes);
        var rowOptions = new StudioUiListBoxRowOptions { Trailing = State.Label };
        Ui.PushId((int)allocator.Id);
        var isChosen = StudioUi.ListBoxRow(
            State.Text,
            allocator.Id == State.SelectedAllocator,
            rowOptions);
        Ui.PopId();
        return isChosen;
    }

    private static void ShowAllocator(in MemoryAllocatorStatistics allocator)
    {
        StudioUi.Field("Budget"u8, "{0}"u8, allocator.Budget);
        ShowBytesField("Used"u8, allocator.AllocatedBytes);
        ShowBytesField("Peak"u8, allocator.PeakBytes);
        ShowBytesField("Capacity"u8, allocator.CapacityBytes);
        StudioUi.Field("Blocks"u8, "{0}"u8, allocator.LiveCount);
        StudioUi.Field("Allocations"u8, "{0}"u8, allocator.AllocationCount);
        StudioUi.Field("Frees"u8, "{0}"u8, allocator.FreeCount);
    }

    private static void ShowBytesField(StringSpan label, long bytes)
    {
        State.Label.Clear();
        AppendBytes(bytes);
        StudioUi.Field(label, State.Label);
    }

    private static void ShowBytes(long bytes)
    {
        State.Label.Clear();
        AppendBytes(bytes);
        StudioUi.TableCell(State.Label);
    }

    private static void AppendBytes(long bytes)
    {
        if (bytes >= Gigabyte)
        {
            _ = State.Label.AppendFormat("{0:F1} GB"u8, (double)bytes / Gigabyte);
        }
        else if (bytes >= Megabyte)
        {
            _ = State.Label.AppendFormat("{0:F1} MB"u8, (double)bytes / Megabyte);
        }
        else if (bytes >= Kilobyte)
        {
            _ = State.Label.AppendFormat("{0:F1} KB"u8, (double)bytes / Kilobyte);
        }
        else
        {
            _ = State.Label.AppendFormat("{0} B"u8, bytes);
        }
    }
}
