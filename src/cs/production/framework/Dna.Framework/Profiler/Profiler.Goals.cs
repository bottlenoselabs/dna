// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;

namespace bottlenoselabs.Dna.Framework;

public static partial class Profiler
{
    public const int MaximumGoalCount = 64;

    public static long TimedFrameCount => IsEnabled ? State.FrameNumber : 0;

    public static void SetGoal(ReadOnlySpan<byte> name, TimeSpan goal)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        StringName goalName = name;
        var ticks = GetTicks(goal);
        var isKept = KeepGoal(
            ref state.Goals,
            ref state.GoalCount,
            goalName,
            ticks);
        if (!isKept)
        {
            return;
        }

        for (var i = 0; i < state.NodeCount; i++)
        {
            ref var node = ref state.Nodes[i];
            if (node.Name == goalName)
            {
                node.GoalTicks = ticks;
                node.OverGoalFrameCount = 0;
            }
        }
    }

    public static void SetJobGoal(ReadOnlySpan<byte> name, TimeSpan goal)
    {
        if (!IsEnabled)
        {
            return;
        }

        ref var state = ref State;
        StringName goalName = name;
        var ticks = GetTicks(goal);
        state.JobsLock.Enter();
        var isKept = KeepGoal(
            ref state.JobGoals,
            ref state.JobGoalCount,
            goalName,
            ticks);
        if (isKept)
        {
            SetGoalOfJobNodes(ref state, goalName, ticks);
        }

        state.JobsLock.Exit();
    }

    private static void SetGoalOfJobNodes(
        ref ProfilerState state,
        in StringName name,
        long ticks)
    {
        for (var i = 0; i < state.JobNodeCount; i++)
        {
            ref var node = ref state.JobNodes[i];
            if (node.Name == name)
            {
                node.GoalTicks = ticks;
                node.OverGoalFrameCount = 0;
            }
        }
    }

    private static long GetTicks(TimeSpan goal)
    {
        var seconds = goal.Ticks / (double)TimeSpan.TicksPerSecond;
        return Math.Max((long)(seconds * Stopwatch.Frequency), 0);
    }

    private static bool KeepGoal(
        ref ProfilerGoals goals,
        ref int goalCount,
        in StringName name,
        long ticks)
    {
        for (var i = 0; i < goalCount; i++)
        {
            ref var kept = ref goals[i];
            if (kept.Name != name)
            {
                continue;
            }

            if (ticks == 0)
            {
                goalCount--;
                ref var last = ref goals[goalCount];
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

        if (goalCount == MaximumGoalCount)
        {
            Log.Warning("The profiler has no room for more than {0} goals, so '{1}' has none."u8, MaximumGoalCount, name);
            return false;
        }

        ref var goal = ref goals[goalCount];
        goal.Name = name;
        goal.Ticks = ticks;
        goalCount++;
        return true;
    }

    private static long GetGoalTicks(
        ref ProfilerGoals goals,
        int goalCount,
        in StringName name)
    {
        for (var i = 0; i < goalCount; i++)
        {
            ref var goal = ref goals[i];
            if (goal.Name == name)
            {
                return goal.Ticks;
            }
        }

        return 0;
    }
}
