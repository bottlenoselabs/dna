// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Hunters
{
    public const int CarbonOfAHunter = 2_000_000;
    public const int CarbonToHaveYoung = 3 * CarbonOfAHunter;
    public const int CarbonWhenStarving = CarbonOfAHunter / 2;
    public const float ShareBreathedPerDay = 0.03f;
    public const float ShareOfPreyKept = 0.6f;
    public const int DaysBetweenMeals = 3;
    public const int DaysToLive = 5 * Climate.DaysPerYear;
    public const int GrazersToArrive = 2000;
    public const int FirstCount = 10;
    public const int MovesPerDay = 2;
    public const int FarthestSensed = 12;
    public const float ChanceToCatchFed = 0.25f;
    public const float ChanceToCatchHungry = 0.6f;
    public const float StrayIsEasierToCatch = 2;

    public static void AddSystems(World world)
    {
        world.Set(default(HunterTotals));
        world.AddSystem(new Hunting(world), SystemPhase.OnUpdate);
    }

    internal static int GetBreathed(int carbon)
    {
        return (int)(carbon * ShareBreathedPerDay);
    }

    internal static float GetChanceToCatch(
        bool isHungry,
        bool isStray)
    {
        var chance = isHungry ? ChanceToCatchHungry : ChanceToCatchFed;
        return Math.Min(isStray ? chance * StrayIsEasierToCatch : chance, 1);
    }

    internal static Fate GetFate(
        in Hunter hunter,
        float temperature,
        float fractionOfOxygen)
    {
        var isStarving = hunter.Carbon < CarbonWhenStarving;
        var isOld = hunter.Days > DaysToLive;
        var isTooColdOrHot = temperature < Grazers.ColdestToLive || temperature > Grazers.HottestToLive;
        var isOutOfBreath = fractionOfOxygen < Grazers.LeastOxygen;
        if (isStarving || isOld || isTooColdOrHot || isOutOfBreath)
        {
            return Fate.Dies;
        }

        return hunter.Carbon >= CarbonToHaveYoung ? Fate.HasYoung : Fate.Lives;
    }
}
