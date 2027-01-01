// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

public static partial class DevUi
{
    internal const int MaximumAreaCount = MaximumKindCount + 1;
    private const int MaximumSampleCount = 256;
    private const int RecentSeconds = 60;

    private static int AreaCount => Math.Min(Memory.Budgets.Length, MaximumAreaCount);

    private static void SampleMemory(ref DevUiMemorySamples samples, TimeSpan time)
    {
        if (!samples.Items.IsAlive)
        {
            samples.Items = ArrayBounded.Create<DevUiMemorySample>(Memory.Allocator, MaximumSampleCount);
        }

        var items = samples.Items;
        if (items.IsEmpty)
        {
            samples.StartTime = time;
            samples.SecondsBetweenOld = 1;
        }

        var second = (int)(time - samples.StartTime).TotalSeconds;
        if (!items.IsEmpty && items[items.Count - 1].Second >= second)
        {
            return;
        }

        _ = items.Add(default);
        ref var sample = ref items[items.Count - 1];
        sample.Second = second;
        StackBudgets(ref sample);
        RemoveOldSamples(samples);
        while (items.Count == MaximumSampleCount)
        {
            samples.SecondsBetweenOld *= 2;
            RemoveOldSamples(samples);
        }
    }

    private static void StackBudgets(ref DevUiMemorySample sample)
    {
        var budgets = Memory.Budgets;
        var stackedBytes = 0L;
        for (var i = 0; i < budgets.Length; i++)
        {
            stackedBytes += budgets[i].Allocated;
            sample.StackedBytes[Math.Min(i, MaximumAreaCount - 1)] = stackedBytes;
        }
    }

    private static void RemoveOldSamples(in DevUiMemorySamples samples)
    {
        var items = samples.Items;
        var firstRecentSecond = items[items.Count - 1].Second - RecentSeconds;
        for (var i = items.Count - 1; i > 0; i--)
        {
            var second = items[i].Second;
            var step = second / samples.SecondsBetweenOld;
            var stepBefore = items[i - 1].Second / samples.SecondsBetweenOld;
            var isMarked = items[i].SnapshotNumber > 0;
            if (second < firstRecentSecond && step == stepBefore && !isMarked)
            {
                items.RemoveAt(i);
            }
        }
    }

    private static int FindSample(in DevUiMemorySamples samples, int second)
    {
        var index = samples.Items.Count - 1;
        while (index > 0 && samples.Items[index].Second > second)
        {
            index--;
        }

        return index;
    }

    private static long GetStackedBytes(
        in DevUiMemorySamples samples,
        int index,
        int area)
    {
        return area < 0 ? 0 : samples.Items[index].StackedBytes[area];
    }
}
