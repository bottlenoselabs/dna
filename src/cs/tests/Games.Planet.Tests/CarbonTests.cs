// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class CarbonTests : IDisposable
{
    public CarbonTests()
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
    public void APlanetStartsWithItsFirstAirAndBarePlants()
    {
        var planet = Planet.Create(1);

        Assert.Equal(0, planet.CarbonInPlants);
        Assert.Equal(Air.FirstCarbon, planet.CarbonInAir);
        Assert.Equal(Air.FirstCarbonDioxide, planet.CarbonDioxide, 0.01f);
        Assert.Equal(Air.FirstOxygen, planet.OxygenInAir);
        Assert.Equal(0.01f, planet.FractionOfOxygen, 0.0001f);
        Assert.InRange(planet.FractionOfCarbonDioxide, 0.1f, 0.15f);
        Assert.Equal(planet.AirPressure * planet.FractionOfCarbonDioxide, planet.CarbonDioxide, 0.01f);
        planet.Destroy();
    }

    [Fact]
    public void PlantsTakeCarbonDioxideAndGiveOxygen()
    {
        var planet = Planet.Create(1);
        var carbonDioxide = new List<float>();
        for (var day = 0; day < 120; day++)
        {
            StepADay(ref planet);
            carbonDioxide.Add(planet.CarbonDioxide);
        }

        var carbonInPlants = planet.CarbonInPlants;
        var carbonInGrazers = planet.CarbonInGrazers;
        var oxygen = planet.FractionOfOxygen;
        var oxygenInAir = planet.OxygenInAir;
        var carbonInAir = planet.CarbonInAir;
        var lastCarbonDioxide = planet.CarbonDioxide;
        planet.Destroy();

        Assert.True(carbonInPlants > 0);
        Assert.True(lastCarbonDioxide < Air.FirstCarbonDioxide - 3);
        Assert.Equal(Air.FirstOxygen + carbonInPlants + carbonInGrazers, oxygenInAir);
        Assert.Equal(Air.FirstOxygen + Air.FirstCarbon, oxygenInAir + carbonInAir);
        Assert.True(oxygen > 0.016f);
        Assert.True(carbonDioxide.Zip(carbonDioxide.Skip(1)).Take(30).All(static pair => pair.Second <= pair.First));
    }

    [Fact]
    public void TheCarbonIsKept()
    {
        var planet = Planet.Create(1);
        for (var day = 0; day < 90; day++)
        {
            StepADay(ref planet);
            var carbonInCells = 0L;
            foreach (var carbon in planet.CarbonOfCells)
            {
                carbonInCells += carbon;
            }

            Assert.Equal(carbonInCells, planet.CarbonInPlants);
            Assert.Equal(Air.FirstCarbon, planet.CarbonInAir + planet.CarbonInPlants + planet.CarbonInGrazers);
            Assert.Equal(Air.FirstCarbon, planet.Carbon);
        }

        Assert.True(planet.GrazerCount > Grazers.FirstCount, $"{planet.GrazerCount} grazers.");

        planet.Destroy();
    }

    [Fact]
    public void TheCarbonDioxideBlanketFollowsTheCarbonDioxide()
    {
        var planet = Planet.Create(1);
        Assert.Equal(Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide), planet.FractionLetThroughByCarbonDioxide);
        for (var day = 0; day < 60; day++)
        {
            StepADay(ref planet);
        }

        var carbonDioxide = planet.CarbonDioxide;
        var letThrough = planet.FractionLetThroughByCarbonDioxide;
        planet.Destroy();

        Assert.Equal(Layers.GetFractionLetThroughByCarbonDioxide(carbonDioxide), letThrough);
        Assert.True(letThrough > Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide));
    }

    private static void StepADay(ref Planet planet)
    {
        var left = Climate.StepsPerDay;
        while (left > 0)
        {
            left -= planet.Step(left);
        }
    }
}
