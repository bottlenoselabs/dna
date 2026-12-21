// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal readonly struct Blowing : ISystem
{
    public static float BudgetShare => 0.01f;

    public static int ProgressesPerRun => Climate.StepsPerDay;

    public void Run(World world)
    {
        var daysOfYearGone = (world.Get<Day>().Number % Climate.DaysPerYear) + 1;
        var sunDirection = Sun.GetDirection(daysOfYearGone);
        world.Get<Air>().Measure(world.Get<Cells>(), sunDirection);
    }

    public void Destroy()
    {
    }
}
