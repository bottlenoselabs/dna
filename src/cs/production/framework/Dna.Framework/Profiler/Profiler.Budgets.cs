// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    public static long TimedFrameCount => IsEnabled ? State.FrameNumber : 0;

    internal static void SetFrameTimeBudget(TimeSpan budget)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        state.FrameTimeBudgetTicks = GetTicks(budget);
        state.AreBudgetsAddedUp = false;
    }

    private static void AddUpBudgets(ref ProfilerState state)
    {
        for (var i = 0; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            node.BudgetTicks = 0;
            node.GivenBudgetTicks = 0;
            node.HasBlockWithoutBudget = false;
        }

        for (var i = state.NodeCount - 1; i > FrameNode; i--)
        {
            ref var node = ref state.Nodes[i];
            var hasBudgetsInIt = node.GivenBudgetTicks > 0;
            if (!hasBudgetsInIt)
            {
                node.BudgetTicks = node.StatedBudgetTicks;
                node.GivenBudgetTicks = node.StatedBudgetTicks;
            }
            else if (node.HasBlockWithoutBudget)
            {
                node.BudgetTicks = 0;
            }

            if (hasBudgetsInIt && node.StatedBudgetTicks > 0)
            {
                WarnThatItsBudgetIsTheSum(ref node);
            }

            ref var parent = ref state.Nodes[node.Parent];
            parent.BudgetTicks += node.BudgetTicks;
            parent.GivenBudgetTicks += node.GivenBudgetTicks;
            parent.HasBlockWithoutBudget |= node.BudgetTicks == 0;
        }

        state.Nodes[FrameNode].BudgetTicks = state.FrameTimeBudgetTicks;
        state.AreBudgetsAddedUp = true;
    }

    private static void WarnThatItsBudgetIsTheSum(ref ProfilerNode node)
    {
        if (node.IsWarnedOfItsBudget)
        {
            return;
        }

        node.IsWarnedOfItsBudget = true;
        Log.Warning("The block '{0}' states a budget and has blocks with budgets in it, so its budget is their sum."u8, node.Name);
    }

    private static long GetTicks(TimeSpan budget)
    {
        var seconds = budget.Ticks / (double)TimeSpan.TicksPerSecond;
        return Math.Max((long)(seconds * Stopwatch.Frequency), 0);
    }
}
