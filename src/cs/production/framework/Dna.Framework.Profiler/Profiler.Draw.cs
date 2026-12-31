// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    internal static void AddDrawJobTime(
        long frameNumber,
        float budgetShare,
        long ticks)
    {
        if (!IsRecording)
        {
            return;
        }

        ref var state = ref State;
        if (frameNumber < state.FirstTimedFrame || !CheckBudgetShare(budgetShare))
        {
            return;
        }

        var openNode = state.CurrentNode;
        state.CurrentNode = FrameNode;
        var index = FindOrAddNode(ref state, "Draw job"u8, default);
        state.CurrentNode = openNode;
        if (index == FrameNode)
        {
            return;
        }

        ref var node = ref state.Nodes[index];
        if (node.BudgetShare <= 0)
        {
            node.BudgetShare = budgetShare;
        }

        node.CountInFrame++;
        node.TicksInFrame += ticks;
    }
}
