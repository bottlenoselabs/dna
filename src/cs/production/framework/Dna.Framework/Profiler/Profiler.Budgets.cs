// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    public const int MaximumBudgetCount = 64;

    public static long TimedFrameCount => IsEnabled ? State.FrameNumber : 0;

    public static void SetBudget(ReadOnlySpan<byte> name, TimeSpan budget)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        StringName budgetName = name;
        var ticks = GetTicks(budget);
        var isKept = KeepBudget(
            ref state.Budgets,
            ref state.BudgetCount,
            budgetName,
            ticks);
        if (!isKept)
        {
            return;
        }

        for (var i = 0; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.Name == budgetName)
            {
                node.BudgetTicks = ticks;
                node.OverBudgetFrameCount = 0;
            }
        }
    }

    public static void SetJobBudget(ReadOnlySpan<byte> name, TimeSpan budget)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        StringName budgetName = name;
        var ticks = GetTicks(budget);
        state.JobsLock.Enter();
        var isKept = KeepBudget(
            ref state.JobBudgets,
            ref state.JobBudgetCount,
            budgetName,
            ticks);
        if (isKept)
        {
            SetBudgetOfJobNodes(ref state, budgetName, ticks);
        }

        state.JobsLock.Exit();
    }

    private static void SetBudgetOfJobNodes(
        ref ProfilerState state,
        in StringName name,
        long ticks)
    {
        for (var i = 0; i < state.JobNodeCount; i++)
        {
            ref var node = ref state.JobNodes[i];
            if (node.Name == name)
            {
                node.BudgetTicks = ticks;
                node.OverBudgetFrameCount = 0;
            }
        }
    }

    private static long GetTicks(TimeSpan budget)
    {
        var seconds = budget.Ticks / (double)TimeSpan.TicksPerSecond;
        return Math.Max((long)(seconds * Stopwatch.Frequency), 0);
    }

    private static bool KeepBudget(
        ref ProfilerBudgets budgets,
        ref int budgetCount,
        in StringName name,
        long ticks)
    {
        for (var i = 0; i < budgetCount; i++)
        {
            ref var kept = ref budgets[i];
            if (kept.Name != name)
            {
                continue;
            }

            if (ticks == 0)
            {
                budgetCount--;
                ref var last = ref budgets[budgetCount];
                kept.Name = last.Name;
                kept.Ticks = last.Ticks;
                return true;
            }

            kept.Ticks = ticks;
            return true;
        }

        if (ticks == 0)
        {
            return true;
        }

        if (budgetCount == MaximumBudgetCount)
        {
            Log.Warning("The profiler has no room for more than {0} budgets, so '{1}' has none."u8, MaximumBudgetCount, name);
            return false;
        }

        ref var budget = ref budgets[budgetCount];
        budget.Name = name;
        budget.Ticks = ticks;
        budgetCount++;
        return true;
    }

    private static long GetBudgetTicks(
        ref ProfilerBudgets budgets,
        int budgetCount,
        in StringName name)
    {
        for (var i = 0; i < budgetCount; i++)
        {
            ref var budget = ref budgets[i];
            if (budget.Name == name)
            {
                return budget.Ticks;
            }
        }

        return 0;
    }
}
