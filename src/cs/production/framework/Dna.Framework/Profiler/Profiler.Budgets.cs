// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    private const float WholeShare = 1.0001f;
    private const float PercentPerShare = 100;

    public static long TimedFrameCount => IsEnabled ? State.FrameNumber : 0;

    internal static void SetFrameTimeBudget(TimeSpan budget)
    {
        if (!IsEnabled)
        {
            return;
        }

        var seconds = budget.Ticks / (double)TimeSpan.TicksPerSecond;
        State.FrameTimeBudgetTicks = Math.Max((long)(seconds * Stopwatch.Frequency), 0);
    }

    internal static int CountBlocksOverHardBudgets()
    {
        if (!IsEnabled)
        {
            return 0;
        }

        ref var state = ref State;
        var count = 0;
        for (var i = FrameNode + 1; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.BudgetShare <= 0 || node.RunTicks <= node.BudgetShare * node.RunShareOfTicks)
            {
                continue;
            }

            count++;
            var percent = node.RunTicks * PercentPerShare / node.RunShareOfTicks;
            var budgetPercent = node.BudgetShare * PercentPerShare;
            ref var shareOf = ref state.Nodes[node.ShareOf];
            Log.Write(LogLevel.Error, "The block '{0}' took {1:F1}% of '{2}' over the run, more than its budget of {3:F1}%."u8, node.Name, percent, shareOf.Name, budgetPercent);
        }

        return count;
    }

    private static void GiveBudgetShare(
        ref ProfilerState state,
        int index,
        float budgetShare)
    {
        if (budgetShare < 0 || budgetShare > 1)
        {
            Checks.Fail("A block of the profiler was begun with a budget of {0} of the block it's in, but a share is from 0 to 1."u8, budgetShare);
            return;
        }

        ref var node = ref state.Nodes[index];
        var shareOf = node.ShareOf;
        node.BudgetShare = budgetShare;
        ref var whole = ref state.Nodes[shareOf];
        whole.GivenBudgetShare += budgetShare;
        if (shareOf == FrameNode && whole.GivenBudgetShare > WholeShare && !whole.IsWarnedOfItsGivenShares)
        {
            whole.IsWarnedOfItsGivenShares = true;
            var givenPercent = whole.GivenBudgetShare * PercentPerShare;
            Log.Warning("The frame's blocks have budgets that add up to {0:F0}% of the frame's budget, more than all of it."u8, givenPercent);
        }
    }

    private static long GetShareOfTicksInFrame(
        ref ProfilerState state,
        in ProfilerNode node)
    {
        if (node.ShareOf == FrameNode && state.FrameTimeBudgetTicks > 0)
        {
            return state.FrameTimeBudgetTicks;
        }

        return state.Nodes[node.ShareOf].TicksInFrame;
    }

    private static void CountBudgets(ref ProfilerState state)
    {
        for (var i = FrameNode + 1; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.CountInFrame == 0)
            {
                continue;
            }

            var shareOfTicks = GetShareOfTicksInFrame(ref state, node);
            node.ShareOfTicks += shareOfTicks;
            if (node.BudgetShare <= 0)
            {
                continue;
            }

            node.RunTicks += node.TicksInFrame;
            node.RunShareOfTicks += shareOfTicks;
            if (node.TicksInFrame > node.BudgetShare * shareOfTicks)
            {
                node.OverBudgetFrameCount++;
            }
        }
    }
}
