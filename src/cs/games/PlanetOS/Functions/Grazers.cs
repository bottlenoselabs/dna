// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Grazers
{
    public const int CarbonOfAGrazer = 1_000_000;
    public const int CarbonToHaveYoung = 2 * CarbonOfAGrazer;
    public const int CarbonWhenStarving = CarbonOfAGrazer / 2;
    public const int AppetitePerDay = CarbonOfAGrazer / 5;
    public const float ShareBreathedPerDay = 0.05f;
    public const float ShareOfPlantsEatenPerDay = 0.005f;
    public const float ColdestToLive = -15;
    public const float HottestToLive = 45;
    public const float OxygenToArrive = 0.018f;
    public const float LeastOxygen = 0.015f;
    public const int DaysToLive = 3 * Climate.DaysPerYear;
    public const int FirstCount = 100;
    public const int HerdCount = 5;
    public const int LargestHerd = 300;
    public const int DaysBetweenMigrations = 90;
    public const int MigratingCount = 20;
    public const int CarbonToMigrateTo = 4 * CarbonToHaveYoung;
    public const float FarthestFromHerd = 0.5f;
    public const float ChanceToMove = 0.5f;
    public const float MoreFoodToMove = 1.2f;

    private const float NearestToEdgeOfCell = 0.15f;

    public static void AddSystems(World world)
    {
        world.Set(default(GrazerTotals));
        world.AddSystem(new Eating(world), SystemPhase.OnUpdate);
        world.AddSystem(
            default(GrazingStep),
            world.Get<Cells>().Query,
            SystemPhase.OnUpdate);
        world.AddSystem(
            default(GrazersStep),
            world.Query<Place, Grazer>().With<ChildOf>(),
            SystemPhase.OnUpdate);
        world.AddSystem(new Fates(world), SystemPhase.PostUpdate);
        world.AddSystem(new Counting(world), SystemPhase.OnStore);
    }

    public static int WritePlaces(
        World world,
        Span<Vector4> places,
        out int firstHungry,
        out int firstHunter)
    {
        var grazers = world.Query<Place, Grazer>();
        var count = 0;
        WritePlaces(world, grazers.Without<Hungry>(), places, ref count);
        firstHungry = count;
        WritePlaces(world, grazers.With<Hungry>(), places, ref count);
        firstHunter = count;
        WritePlaces(world, world.Query<Place, Hunter>(), places, ref count);
        return count;
    }

    internal static int GetFoodOfEach(
        int plants,
        int count)
    {
        var eaten = Math.Min((int)(plants * ShareOfPlantsEatenPerDay), count * AppetitePerDay);
        return eaten / count;
    }

    internal static int GetBreathed(int carbon)
    {
        return (int)(carbon * ShareBreathedPerDay);
    }

    internal static Fate GetFate(
        in Grazer grazer,
        float temperature,
        float fractionOfOxygen)
    {
        var isStarving = grazer.Carbon < CarbonWhenStarving;
        var isOld = grazer.Days > DaysToLive;
        var isTooColdOrHot = temperature < ColdestToLive || temperature > HottestToLive;
        var isOutOfBreath = fractionOfOxygen < LeastOxygen;
        if (isStarving || isOld || isTooColdOrHot || isOutOfBreath)
        {
            return Fate.Dies;
        }

        return grazer.Carbon >= CarbonToHaveYoung ? Fate.HasYoung : Fate.Lives;
    }

    internal static Vector3 GetDirectionInCell(
        int cell,
        uint random)
    {
        const float span = 1 - (2 * NearestToEdgeOfCell);
        var right = NearestToEdgeOfCell + (span * Noise.GetFraction(Noise.Mix(random)));
        var up = NearestToEdgeOfCell + (span * Noise.GetFraction(Noise.Mix(random ^ 0x5bd1e995)));
        return Grid.GetDirection(cell, right, up);
    }

    internal static ArrayFixed<int> CreateCellNumbers()
    {
        var numbers = ArrayFixed.Create<int>(Memory.Allocator, Grid.CellCount);
        for (var cell = 0; cell < Grid.CellCount; cell++)
        {
            _ = numbers.Add(0);
        }

        return numbers;
    }

    private static void WritePlaces(
        World world,
        EntityQuery query,
        Span<Vector4> places,
        ref int count)
    {
        ReadOnlySpan<Ground> ground = world.Get<Cells>().Ground;
        foreach (var table in query)
        {
            foreach (ref readonly var place in table.GetSpan<Place>())
            {
                if (count == places.Length)
                {
                    return;
                }

                places[count] = new Vector4(place.Direction, ground[place.Cell].Height);
                count++;
            }
        }
    }
}
