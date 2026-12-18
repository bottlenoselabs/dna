// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetCarbonTests : IDisposable
{
    public PlanetCarbonTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        Assert.False(Jobs.Initialize().IsError);
        Assert.False(Entities.Initialize().IsError);
    }

    public void Dispose()
    {
        Entities.Shutdown();
        Jobs.Shutdown();
        Memory.Shutdown();
    }

    [Fact]
    public void APlanetStartsWithItsFirstAirAndBarePlants()
    {
        var planet = Planet.Create(1);

        Assert.Equal(0, planet.CarbonInPlants);
        Assert.Equal(PlanetAir.FirstCarbon, planet.CarbonInAir);
        Assert.Equal(PlanetAir.FirstCarbonDioxide, planet.CarbonDioxide, 0.01f);
        Assert.Equal(PlanetAir.FirstOxygen, planet.OxygenInAir);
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
        Assert.True(lastCarbonDioxide < PlanetAir.FirstCarbonDioxide - 3);
        Assert.Equal(PlanetAir.FirstOxygen + carbonInPlants + carbonInGrazers, oxygenInAir);
        Assert.Equal(PlanetAir.FirstOxygen + PlanetAir.FirstCarbon, oxygenInAir + carbonInAir);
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
            Assert.Equal(PlanetAir.FirstCarbon, planet.CarbonInAir + planet.CarbonInPlants + planet.CarbonInGrazers);
            Assert.Equal(PlanetAir.FirstCarbon, planet.Carbon);
        }

        Assert.True(planet.GrazerCount > PlanetGrazers.FirstCount, $"{planet.GrazerCount} grazers.");

        planet.Destroy();
    }

    [Fact]
    public void TheCarbonDioxideBlanketFollowsTheCarbonDioxide()
    {
        var planet = Planet.Create(1);
        Assert.Equal(PlanetLayers.GetFractionLetThroughByCarbonDioxide(PlanetAir.FirstCarbonDioxide), planet.FractionLetThroughByCarbonDioxide);
        for (var day = 0; day < 60; day++)
        {
            StepADay(ref planet);
        }

        var carbonDioxide = planet.CarbonDioxide;
        var letThrough = planet.FractionLetThroughByCarbonDioxide;
        planet.Destroy();

        Assert.Equal(PlanetLayers.GetFractionLetThroughByCarbonDioxide(carbonDioxide), letThrough);
        Assert.True(letThrough > PlanetLayers.GetFractionLetThroughByCarbonDioxide(PlanetAir.FirstCarbonDioxide));
    }

    private static void StepADay(ref Planet planet)
    {
        var left = PlanetClimate.StepsPerDay;
        while (left > 0)
        {
            left -= planet.Step(left);
        }
    }
}
