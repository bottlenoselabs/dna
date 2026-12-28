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
    private static readonly EditorUiListBoxOptions AllocatorListOptions = new() { RowCount = 8 };

    private static void ShowMemory()
    {
        ShowBudgets();
        if (EditorUi.BeginPanel("ALLOCATORS"u8, SubsectionOptions))
        {
            ShowAllocators();
            EditorUi.EndPanel();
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
        EditorUi.Text(State.Label.AsUtf8());
        ShowMemoryBudget();
        ShowMemoryPlot();
        EditorUi.BeginTable();
        EditorUi.TableColumn("BUDGET"u8);
        EditorUi.TableColumnNumber("LIMIT"u8, BytesColumnWidth);
        EditorUi.TableColumnNumber("USED"u8, BytesAndPercentColumnWidth);
        EditorUi.TableColumnNumber("LEFT"u8, BytesAndPercentColumnWidth);
        EditorUi.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        EditorUi.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            EditorUi.TableRow();
            EditorUi.TableCell("{0}"u8, budget.Name);
            ShowBytes(budget.Limit);
            ShowBytesOfLimit(budget.Allocated, budget.Limit);
            ShowBytesLeft(budget.Limit - budget.Allocated, budget.Limit);
            ShowBytes(budget.Peak);
            if (budget.OverCount > 0)
            {
                EditorUi.TableCell("{0}"u8, budget.OverCount);
            }
            else
            {
                EditorUi.TableCell(default);
            }
        }

        EditorUi.EndTable();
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
            _ = State.MemoryMegabytes.PopFront();
        }

        _ = State.MemoryMegabytes.PushBack((float)allocated / Megabyte);
    }

    private static void ShowMemoryPlot()
    {
        if (State.MemoryMegabytes.Count == 0)
        {
            return;
        }

        State.Label.Clear();
        AppendBytes((long)(State.MemoryMegabytes.PeekBack() * Megabyte));
        var plotOptions = new EditorUiPlotOptions
        {
            Minimum = 0,
            Maximum = (float)Math.Max(Memory.Size, Memory.GivenBudgetBytes) * PlotHeadroom / Megabyte,
            Size = MemoryPlotSize,
            HasColumnPerValue = true,
            Overlay = State.Label.AsUtf8(),
            Threshold = (float)Memory.Size / Megabyte,
            ThresholdLabel = "Budget"u8
        };
        EditorUi.Plot(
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
        EditorUi.Text(State.Label.AsUtf8());
    }

    private static void ShowBytesLeft(long bytes, long limit)
    {
        if (bytes < 0)
        {
            EditorUi.TableCell(default);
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

        EditorUi.TableCell(State.Label.AsUtf8());
    }

    private static void ShowAllocators()
    {
        var allocators = State.Allocators.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(allocators);
        var selected = -1;
        EditorUi.BeginForm();
        if (EditorUi.BeginListBox("Allocator"u8, AllocatorListOptions))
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

            EditorUi.EndListBox();
        }

        if (selected >= 0)
        {
            ShowAllocator(allocators[selected]);
        }

        EditorUi.EndForm();
        var hidden = Memory.AllocatorCount - count;
        if (hidden > 0)
        {
            EditorUi.Text("and {0} more"u8, hidden);
        }
    }

    private static bool ShowAllocatorRow(in MemoryAllocatorStatistics allocator)
    {
        State.Text.Clear();
        _ = State.Text.AppendFormat("{0}"u8, allocator.Name);
        State.Label.Clear();
        AppendBytes(allocator.AllocatedBytes);
        var rowOptions = new EditorUiListBoxRowOptions { Trailing = State.Label.AsUtf8() };
        Ui.PushId((int)allocator.Id);
        var isChosen = EditorUi.ListBoxRow(
            State.Text.AsUtf8(),
            allocator.Id == State.SelectedAllocator,
            rowOptions);
        Ui.PopId();
        return isChosen;
    }

    private static void ShowAllocator(in MemoryAllocatorStatistics allocator)
    {
        EditorUi.Field("Budget"u8, "{0}"u8, allocator.Budget);
        ShowBytesField("Used"u8, allocator.AllocatedBytes);
        ShowBytesField("Peak"u8, allocator.PeakBytes);
        ShowBytesField("Capacity"u8, allocator.CapacityBytes);
        EditorUi.Field("Blocks"u8, "{0}"u8, allocator.LiveCount);
        EditorUi.Field("Allocations"u8, "{0}"u8, allocator.AllocationCount);
        EditorUi.Field("Frees"u8, "{0}"u8, allocator.FreeCount);
    }

    private static void ShowBytesField(ReadOnlySpan<byte> label, long bytes)
    {
        State.Label.Clear();
        AppendBytes(bytes);
        EditorUi.Field(label, State.Label.AsUtf8());
    }

    private static void ShowBytes(long bytes)
    {
        State.Label.Clear();
        AppendBytes(bytes);
        EditorUi.TableCell(State.Label.AsUtf8());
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
