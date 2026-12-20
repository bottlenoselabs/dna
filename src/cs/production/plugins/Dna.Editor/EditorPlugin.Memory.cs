// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public partial struct EditorPlugin
{
    private const int MaximumAllocatorCount = 64;
    private const float BytesColumnWidth = 88;
    private const long Kilobyte = 1024;
    private const long Megabyte = 1024 * Kilobyte;
    private const long Gigabyte = 1024 * Megabyte;

    private static MemoryBlock _allocators;

    private static void ShowMemory()
    {
        if (!_text.IsAlive || !Ui.CollapsingHeader("Memory"u8))
        {
            return;
        }

        Ui.Indent();
        ShowBudgets();
        if (Ui.CollapsingHeader("Allocators"u8))
        {
            ShowAllocators();
        }

        Ui.Unindent();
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
        Ui.BeginTable();
        Ui.TableColumn("BUDGET"u8);
        Ui.TableColumnNumber("USED"u8, BytesColumnWidth);
        Ui.TableColumnNumber("LIMIT"u8, BytesColumnWidth);
        Ui.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        Ui.TableColumnNumber("OVER"u8, NumberColumnWidth);
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            Ui.TableRow();
            Ui.TableCell("{0}"u8, budget.Name);
            ShowBytes(budget.Allocated);
            ShowBytes(budget.Limit);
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

    private static void ShowAllocators()
    {
        var allocators = _allocators.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(allocators);
        Ui.BeginTable();
        Ui.TableColumn("ALLOCATOR"u8);
        Ui.TableColumnNumber("USED"u8, BytesColumnWidth);
        Ui.TableColumnNumber("PEAK"u8, BytesColumnWidth);
        Ui.TableColumnNumber("BLOCKS"u8, NumberColumnWidth);
        for (var i = 0; i < count; i++)
        {
            ref readonly var allocator = ref allocators[i];
            Ui.TableRow();
            Ui.TableCell("{0}"u8, allocator.Name);
            ShowBytes(allocator.AllocatedBytes);
            ShowBytes(allocator.PeakBytes);
            Ui.TableCell("{0}"u8, allocator.LiveCount);
        }

        Ui.EndTable();
        var hidden = Memory.AllocatorCount - count;
        if (hidden > 0)
        {
            Ui.Text("and {0} more"u8, hidden);
        }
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
