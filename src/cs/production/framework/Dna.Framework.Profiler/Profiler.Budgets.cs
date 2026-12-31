// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    private const float WholeFrameShare = 1;
    private const float RoundingShare = 0.0001f;
    private const float PercentPerShare = 100;

    public static long TimedFrameCount => IsEnabled ? State.TimedFrameCount : 0;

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
            if (node.RunFrameCount == 0)
            {
                continue;
            }

            var budgetTicks = node.BudgetShare * (double)state.FrameTimeBudgetTicks * node.RunFrameCount;
            var percent = node.RunTicks * PercentPerShare / ((double)state.FrameTimeBudgetTicks * node.RunFrameCount);
            var budgetPercent = node.BudgetShare * PercentPerShare;
            if (node.RunTicks <= budgetTicks)
            {
                Log.Info("The block '{0}' took {1:F2}% of the frame on average, within its budget of {2:F1}%."u8, node.Name, percent, budgetPercent);
                continue;
            }

            count++;
            Log.Write(LogLevel.Error, "The block '{0}' took {1:F2}% of the frame on average, more than its budget of {2:F1}%."u8, node.Name, percent, budgetPercent);
        }

        return count;
    }

    private static void GiveBudgetShare(
        ref ProfilerState state,
        int index,
        float budgetShare)
    {
        if (!CheckBudgetShare(budgetShare))
        {
            return;
        }

        ref var node = ref state.Nodes[index];
        node.BudgetShare = budgetShare;
        var budgeted = node.Parent;
        while (budgeted != FrameNode && state.Nodes[budgeted].BudgetShare <= 0)
        {
            budgeted = state.Nodes[budgeted].Parent;
        }

        ref var whole = ref state.Nodes[budgeted];
        var wholeShare = budgeted == FrameNode ? WholeFrameShare : whole.BudgetShare;
        whole.GivenBudgetShare += budgetShare;
        if (whole.GivenBudgetShare > wholeShare + RoundingShare && !whole.IsWarnedOfItsGivenShares)
        {
            whole.IsWarnedOfItsGivenShares = true;
            var givenPercent = whole.GivenBudgetShare * PercentPerShare;
            var wholePercent = wholeShare * PercentPerShare;
            Log.Warning("The blocks in '{0}' have budgets that add up to {1:F1}% of the frame, more than its own {2:F1}%."u8, whole.Name, givenPercent, wholePercent);
        }
    }

    private static bool CheckBudgetShare(float budgetShare)
    {
        if (budgetShare < 0 || budgetShare > WholeFrameShare)
        {
            Checks.Fail("A block of the profiler has a budget of {0} of the frame, but a share is from 0 to 1."u8, budgetShare);
            return false;
        }

        return true;
    }

    private static void CountBudgets(ref ProfilerState state)
    {
        var frameTimeBudgetTicks = state.FrameTimeBudgetTicks;
        if (frameTimeBudgetTicks <= 0)
        {
            return;
        }

        for (var i = FrameNode + 1; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.CountInFrame == 0)
            {
                continue;
            }

            if (node.BudgetShare <= 0)
            {
                continue;
            }

            node.RunTicks += node.TicksInFrame;
            node.RunFrameCount++;
            if (node.TicksInFrame > node.BudgetShare * frameTimeBudgetTicks)
            {
                node.OverBudgetFrameCount++;
            }
        }
    }
}
