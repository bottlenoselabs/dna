// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class HuntersTests : IDisposable
{
    private const int MostDaysBeforeArriving = 360;

    public HuntersTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
    }

    public void Dispose()
    {
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void HungryGrazersAndStraysAreEasierToCatch()
    {
        var fed = Hunters.GetChanceToCatch(false, false);
        var hungry = Hunters.GetChanceToCatch(true, false);

        Assert.True(hungry > fed);
        Assert.Equal(fed * Hunters.StrayIsEasierToCatch, Hunters.GetChanceToCatch(false, true));
        Assert.InRange(Hunters.GetChanceToCatch(true, true), hungry, 1);
    }

    [Theory]
    [InlineData(Hunters.CarbonWhenStarving - 1, 0, 15f, 0.02f)]
    [InlineData(Hunters.CarbonOfAHunter, Hunters.DaysToLive + 1, 15f, 0.02f)]
    [InlineData(Hunters.CarbonOfAHunter, 0, Grazers.ColdestToLive - 1, 0.02f)]
    [InlineData(Hunters.CarbonOfAHunter, 0, Grazers.HottestToLive + 1, 0.02f)]
    [InlineData(Hunters.CarbonOfAHunter, 0, 15f, Grazers.LeastOxygen - 0.001f)]
    public void AHunterDiesWhenItStarvesGrowsOldFreezesOverheatsOrRunsOutOfOxygen(
        int carbon,
        int days,
        float temperature,
        float fractionOfOxygen)
    {
        var hunter = new Hunter
        {
            Carbon = carbon,
            Days = days
        };

        Assert.Equal(Fate.Dies, Hunters.GetFate(hunter, temperature, fractionOfOxygen));
    }

    [Fact]
    public void AHunterThatHasCaughtEnoughHasYoung()
    {
        var wellFed = new Hunter { Carbon = Hunters.CarbonToHaveYoung };
        var fed = new Hunter { Carbon = Hunters.CarbonOfAHunter };

        Assert.Equal(Fate.HasYoung, Hunters.GetFate(wellFed, 15, 0.02f));
        Assert.Equal(Fate.Lives, Hunters.GetFate(fed, 15, 0.02f));
    }

    [Fact]
    public void HuntersArriveOnceThereAreEnoughGrazersFollowHerdsAndHaveYoung()
    {
        var planet = Planet.Create(1);
        var days = 0;
        while (!planet.HaveHuntersArrived && days < MostDaysBeforeArriving)
        {
            Assert.Equal(0, planet.HunterCount);
            StepADay(ref planet);
            days++;
        }

        var grazerCount = planet.GrazerCount;
        var hunterCount = planet.HunterCount;
        var following = planet.World.Query<Hunter>().With<Follows>().Count;
        for (var day = 0; day < 120; day++)
        {
            StepADay(ref planet);
        }

        var laterHunterCount = planet.HunterCount;
        var places = new Vector4[planet.GrazerCount + planet.HunterCount];
        var count = planet.WriteAnimals(places, out _, out var firstHunter);
        planet.Destroy();

        Assert.True(grazerCount >= Hunters.GrazersToArrive, $"{grazerCount} grazers.");
        Assert.Equal(Hunters.FirstCount, hunterCount);
        Assert.Equal(hunterCount, following);
        Assert.True(laterHunterCount > Hunters.FirstCount, $"{laterHunterCount} hunters.");
        Assert.Equal(laterHunterCount, count - firstHunter);
    }

    private static void StepADay(ref Planet planet)
    {
        for (var step = 0; step < Climate.StepsPerDay; step++)
        {
            planet.Step();
        }
    }
}
