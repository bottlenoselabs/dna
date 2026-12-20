// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Budgets
{
    public static void Set()
    {
        if (!Profiler.IsEnabled)
        {
            return;
        }

        SetBudget("Steps"u8, 12);
        SetBudget("Air, climate and plants"u8, 9);
        SetBudget("Planet"u8, 3);
        SetBudget("Eating"u8, 0.8);
        SetBudget("Hunting"u8, 0.5);
        SetBudget("Fates"u8, 0.3);
        SetBudget("Counting"u8, 0.6);
        SetBudget("Measuring"u8, 0.3);
        SetBudget("Blowing"u8, 0.5);
        SetBudget("State hash"u8, 1);
        SetBudget("Ui"u8, 1);
        SetBudget("Picture"u8, 1);
        SetJobBudget("AirStep"u8, 40);
        SetJobBudget("ClimateCellsStep"u8, 25);
        SetJobBudget("PlantsStep"u8, 4);
    }

    private static void SetBudget(ReadOnlySpan<byte> name, double milliseconds)
    {
        Profiler.SetBudget(name, TimeSpan.FromMilliseconds(milliseconds));
    }

    private static void SetJobBudget(ReadOnlySpan<byte> name, double milliseconds)
    {
        Profiler.SetJobBudget(name, TimeSpan.FromMilliseconds(milliseconds));
    }
}
