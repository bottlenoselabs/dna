// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Editor;

public static partial class InGameEditor
{
    private const int MaximumAllocatorCount = 64;
    private const long Kilobyte = 1024;
    private const long Megabyte = 1024 * Kilobyte;
    private const long Gigabyte = 1024 * Megabyte;

    private static MemoryBlock _allocators;

    public static void ShowMemory()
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
        for (var i = 0; i < budgets.Length; i++)
        {
            var budget = budgets[i];
            _label.Clear();
            _ = _label.AppendFormat("{0}  "u8, budget.Name);
            AppendBytes(budget.Allocated);
            _ = _label.Append(" of "u8);
            AppendBytes(budget.Limit);
            _ = _label.Append(", peak "u8);
            AppendBytes(budget.Peak);
            if (budget.OverCount > 0)
            {
                _ = _label.AppendFormat(", over {0} times"u8, budget.OverCount);
            }

            Ui.Text(_label.AsUtf8());
        }
    }

    private static void ShowAllocators()
    {
        var allocators = _allocators.AsSpan<MemoryAllocatorStatistics>();
        var count = Memory.GetStatistics(allocators);
        for (var i = 0; i < count; i++)
        {
            ref readonly var allocator = ref allocators[i];
            _label.Clear();
            _ = _label.AppendFormat("{0}  "u8, allocator.Name);
            AppendBytes(allocator.AllocatedBytes);
            _ = _label.Append(", peak "u8);
            AppendBytes(allocator.PeakBytes);
            _ = _label.AppendFormat(", {0} live"u8, allocator.LiveCount);
            Ui.Text(_label.AsUtf8());
        }

        var hidden = Memory.AllocatorCount - count;
        if (hidden > 0)
        {
            Ui.Text("and {0} more"u8, hidden);
        }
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
