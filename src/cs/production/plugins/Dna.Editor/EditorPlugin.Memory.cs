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
    private static readonly UiListBoxOptions AllocatorListOptions = new() { RowCount = 8 };

    private static MemoryBlock _allocators;
    private static uint _selectedAllocator;
    private static DequeFixed<float> _memoryMegabytes;

    private static void ShowMemory()
    {
        if (!_text.IsAlive)
        {
            return;
        }

        var isOpen = Ui.BeginPanel("MEMORY"u8, SectionOptions);
        Ui.Badge(CountBudgetsOver(), UiBadgeStatus.Error);
        if (!isOpen)
        {
            return;
        }

        ShowBudgets();
        if (Ui.BeginPanel("ALLOCATORS"u8, SubsectionOptions))
        {
            ShowAllocators();
            Ui.EndPanel();
        }

        Ui.EndPanel();
    }

    private static void ShowBudgets()
    {
        var budgets = Memory.Budgets;
        var allocated = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        _label.Clear();
        AppendBytes(allocated);
        _ = _label.Append(" of "u8);
        AppendBytes(Memory.Size);
        _ = _label.Append(Memory.IsStruggling ? ", over a budget"u8 : default);
        Ui.Text(_label.AsUtf8());
        ShowMemoryBudget();
        ShowMemoryPlot();
        Ui.BeginTable();
        Ui.TableColumn("BUDGET"u8);
        Ui.TableColumnNumber("LIMIT"u8, BytesColumnWidth);
        Ui.TableColumnNumber("USED"u8, BytesAndPercentColumnWidth);
        Ui.TableColumnNumber("LEFT"u8, BytesAndPercentColumnWidth);
        Ui.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        Ui.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            Ui.TableRow();
            Ui.TableCell("{0}"u8, budget.Name);
            ShowBytes(budget.Limit);
            ShowBytesOfLimit(budget.Allocated, budget.Limit);
            ShowBytesLeft(budget.Limit - budget.Allocated, budget.Limit);
            ShowBytes(budget.Peak);
            if (budget.OverCount > 0)
            {
                Ui.TableCell("{0}"u8, budget.OverCount);
            }
            else
            {
                Ui.TableCell(default);
            }
        }

        Ui.EndTable();
    }

    private static int CountBudgetsOver()
    {
        var count = 0;
        foreach (var budget in Memory.Budgets)
        {
            count += budget.IsOver ? 1 : 0;
        }

        return count;
    }

    private static void AddMemoryUsed()
    {
        var budgets = Memory.Budgets;
        var allocated = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            allocated += budgets[i].Allocated;
        }

        if (_memoryMegabytes.IsFull)
        {
            _ = _memoryMegabytes.PopFront();
        }

        _ = _memoryMegabytes.PushBack((float)allocated / Megabyte);
    }

    private static void ShowMemoryPlot()
    {
        if (_memoryMegabytes.Count == 0)
        {
            return;
        }

        _label.Clear();
        AppendBytes((long)(_memoryMegabytes.PeekBack() * Megabyte));
        var plotOptions = new UiPlotOptions
        {
            Minimum = 0,
            Maximum = (float)Math.Max(Memory.Size, Memory.GivenBudgetBytes) * PlotHeadroom / Megabyte,
            Size = MemoryPlotSize,
            HasColumnPerValue = true,
            Overlay = _label.AsUtf8(),
            Threshold = (float)Memory.Size / Megabyte,
            ThresholdLabel = "Budget"u8
        };
        Ui.Plot(
            "Memory used"u8,
            _memoryMegabytes,
            plotOptions);
    }

    private static void ShowMemoryBudget()
    {
        var size = Memory.Size;
        var given = Memory.GivenBudgetBytes;
        var isOver = given > size;
        _label.Clear();
        _ = _label.Append("Budget "u8);
        AppendBytes(size);
        _ = _label.Append(": "u8);
        AppendBytes(given);
        _ = _label.Append(" given out, "u8);
        AppendBytes(isOver ? given - size : size - given);
        _ = _label.Append(isOver ? " over"u8 : " left"u8);
        Ui.Text(_label.AsUtf8());
    }

    private static void ShowBytesLeft(long bytes, long limit)
    {
        if (bytes < 0)
        {
            Ui.TableCell(default);
            return;
        }

        ShowBytesOfLimit(bytes, limit);
    }

    private static void ShowBytesOfLimit(long bytes, long limit)
    {
        _label.Clear();
        AppendBytes(bytes);
        if (limit > 0)
        {
            var percent = ((bytes * Percent) + (limit / 2)) / limit;
            _ = _label.Append(percent < TenPercent ? "    "u8 : percent < Percent ? "   "u8 : "  "u8);
            _ = _label.AppendFormat("{0}%"u8, percent);
        }

        Ui.TableCell(_label.AsUtf8());
    }

    private static void ShowAllocators()
    {
        var allocators = _allocators.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(allocators);
        var selected = -1;
        Ui.BeginForm();
        if (Ui.BeginListBox("Allocator"u8, AllocatorListOptions))
        {
            for (var i = 0; i < count; i++)
            {
                ref readonly var allocator = ref allocators[i];
                if (ShowAllocatorRow(allocator))
                {
                    _selectedAllocator = allocator.Id;
                }

                selected = allocator.Id == _selectedAllocator ? i : selected;
            }

            Ui.EndListBox();
        }

        if (selected >= 0)
        {
            ShowAllocator(allocators[selected]);
        }

        Ui.EndForm();
        var hidden = Memory.AllocatorCount - count;
        if (hidden > 0)
        {
            Ui.Text("and {0} more"u8, hidden);
        }
    }

    private static bool ShowAllocatorRow(in MemoryAllocatorStatistics allocator)
    {
        _text.Clear();
        _ = _text.AppendFormat("{0}"u8, allocator.Name);
        _label.Clear();
        AppendBytes(allocator.AllocatedBytes);
        var rowOptions = new UiListBoxRowOptions { Trailing = _label.AsUtf8() };
        Ui.PushId((int)allocator.Id);
        var isChosen = Ui.ListBoxRow(
            _text.AsUtf8(),
            allocator.Id == _selectedAllocator,
            rowOptions);
        Ui.PopId();
        return isChosen;
    }

    private static void ShowAllocator(in MemoryAllocatorStatistics allocator)
    {
        Ui.Field("Budget"u8, "{0}"u8, allocator.Budget);
        ShowBytesField("Used"u8, allocator.AllocatedBytes);
        ShowBytesField("Peak"u8, allocator.PeakBytes);
        ShowBytesField("Capacity"u8, allocator.CapacityBytes);
        Ui.Field("Blocks"u8, "{0}"u8, allocator.LiveCount);
        Ui.Field("Allocations"u8, "{0}"u8, allocator.AllocationCount);
        Ui.Field("Frees"u8, "{0}"u8, allocator.FreeCount);
        Ui.Field("Resets"u8, "{0}"u8, allocator.ResetCount);
    }

    private static void ShowBytesField(ReadOnlySpan<byte> label, long bytes)
    {
        _label.Clear();
        AppendBytes(bytes);
        Ui.Field(label, _label.AsUtf8());
    }

    private static void ShowBytes(long bytes)
    {
        _label.Clear();
        AppendBytes(bytes);
        Ui.TableCell(_label.AsUtf8());
    }

    private static void AppendBytes(long bytes)
    {
        if (bytes >= Gigabyte)
        {
            _ = _label.AppendFormat("{0:F1} GB"u8, (double)bytes / Gigabyte);
        }
        else if (bytes >= Megabyte)
        {
            _ = _label.AppendFormat("{0:F1} MB"u8, (double)bytes / Megabyte);
        }
        else if (bytes >= Kilobyte)
        {
            _ = _label.AppendFormat("{0:F1} KB"u8, (double)bytes / Kilobyte);
        }
        else
        {
            _ = _label.AppendFormat("{0} B"u8, bytes);
        }
    }
}
