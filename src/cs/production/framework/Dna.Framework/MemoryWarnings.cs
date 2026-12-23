// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework;

internal static class MemoryWarnings
{
    private const long Megabyte = MemoryOptions.Megabyte;

    public static void LogSizeProblems()
    {
        var asked = Memory.AskedSize;
        var size = Memory.Size;
        var given = Memory.GivenBudgetBytes;
        if (asked < size)
        {
            Log.Write(
                LogLevel.Warning,
                "The memory size asked for, {0} MB, is less than the game needs: it has {1} MB"u8,
                asked / Megabyte,
                size / Megabyte);
        }
        else if (asked > size)
        {
            Log.Write(
                LogLevel.Warning,
                "The memory size asked for, {0} MB, is more than this computer's {1} MB: it has {1} MB"u8,
                asked / Megabyte,
                size / Megabyte);
        }

        if (given > size)
        {
            Log.Write(
                LogLevel.Warning,
                "The memory budgets add up to {0} MB, more than the game's {1} MB"u8,
                given / Megabyte,
                size / Megabyte);
        }
    }

    public static void LogNewlyOverBudget()
    {
        var budgets = Memory.Budgets;
        for (var i = 0; i < budgets.Length; i++)
        {
            ref readonly var budget = ref budgets[i];
            if (budget.TakeNewlyOver())
            {
                Log.Write(
                    LogLevel.Warning,
                    "The memory budget '{0}' went over its {1} MB: {2} MB are in use"u8,
                    budget.Name,
                    budget.Limit / Megabyte,
                    budget.OverBytes / Megabyte);
            }
        }
    }
}
