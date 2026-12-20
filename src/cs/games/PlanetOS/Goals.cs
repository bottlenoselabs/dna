// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Goals
{
    public static void Set()
    {
        if (!Profiler.IsEnabled)
        {
            return;
        }

        SetGoal("Steps"u8, 12);
        SetGoal("Air, climate and plants"u8, 9);
        SetGoal("Planet"u8, 3);
        SetGoal("Eating"u8, 0.8);
        SetGoal("Hunting"u8, 0.8);
        SetGoal("Fates"u8, 0.3);
        SetGoal("Counting"u8, 0.6);
        SetGoal("Measuring"u8, 0.3);
        SetGoal("Blowing"u8, 0.2);
        SetGoal("State hash"u8, 1);
        SetGoal("Ui"u8, 1);
        SetGoal("Picture"u8, 1);
        SetJobGoal("AirStep"u8, 40);
        SetJobGoal("ClimateCellsStep"u8, 25);
        SetJobGoal("PlantsStep"u8, 4);
    }

    private static void SetGoal(ReadOnlySpan<byte> name, double milliseconds)
    {
        Profiler.SetGoal(name, TimeSpan.FromMilliseconds(milliseconds));
    }

    private static void SetJobGoal(ReadOnlySpan<byte> name, double milliseconds)
    {
        Profiler.SetJobGoal(name, TimeSpan.FromMilliseconds(milliseconds));
    }
}
