// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetLayersTests
{
    private const float KelvinAtZeroCelsius = 273.15f;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, PlanetLayers.Count)]
    [InlineData(0.5f, PlanetLayers.Count / 3f)]
    public void LayersThatAbsorbPartOfTheHeatAreLikeFewerWholeLayers(
        float fractionAbsorbed,
        float wholeLayers)
    {
        Assert.Equal(wholeLayers, PlanetLayers.GetWholeLayers(fractionAbsorbed), 0.0001f);
    }

    [Fact]
    public void TwoLayersThatAbsorbAllTheHeatAreTheBooksTwoLayerModel()
    {
        var surface = PlanetLayers.GetTemperatureGivingOff(714);

        var layers = PlanetLayers.GetBalanced(surface, 1);

        Assert.Equal(335, surface + KelvinAtZeroCelsius, 0.5f);
        Assert.Equal(476, PlanetLayers.GetWattsGivenOff(layers.Lower), 0.5f);
        Assert.Equal(238, PlanetLayers.GetWattsGivenOff(layers.Upper), 0.5f);
        Assert.Equal(238, PlanetLayers.GetWattsToSpace(layers, surface, 1), 0.5f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.52f)]
    [InlineData(0.1f)]
    public void ABalancedColumnLetsOutWhatTheWholeLayersSay(float fractionAbsorbed)
    {
        var layers = PlanetLayers.GetBalanced(15, fractionAbsorbed);
        var before = layers;

        var wattsOfSurface = PlanetLayers.Exchange(ref layers, 15, fractionAbsorbed);

        var toSpace = PlanetLayers.GetWattsToSpace(before, 15, fractionAbsorbed);
        var givenOffBySurface = PlanetLayers.GetWattsGivenOff(15);
        Assert.Equal(givenOffBySurface / (1 + PlanetLayers.GetWholeLayers(fractionAbsorbed)), toSpace, 0.1f);
        Assert.Equal(-toSpace, wattsOfSurface, 0.1f);
        Assert.Equal(before.Lower, layers.Lower, 0.0001f);
        Assert.Equal(before.Upper, layers.Upper, 0.0001f);
    }

    [Fact]
    public void ThinAirSettlesWithoutOvershooting()
    {
        var balanced = PlanetLayers.GetBalanced(30, 0.5f);
        var layers = PlanetLayers.GetBalanced(0, 0.5f);

        for (var step = 0; step < 100; step++)
        {
            _ = PlanetLayers.Exchange(ref layers, 30, 0.5f);
            Assert.True(layers.Lower <= balanced.Lower + 0.01f);
            Assert.True(layers.Upper <= balanced.Upper + 0.01f);
        }

        Assert.Equal(balanced.Lower, layers.Lower, 0.01f);
        Assert.Equal(balanced.Upper, layers.Upper, 0.01f);
    }

    [Fact]
    public void EachDoublingOfCarbonDioxideLetsThroughAboutTheSameShareLess()
    {
        var first = PlanetLayers.GetFractionLetThroughByCarbonDioxide(PlanetAir.FirstCarbonDioxide);
        var doubled = PlanetLayers.GetFractionLetThroughByCarbonDioxide(2 * PlanetAir.FirstCarbonDioxide);
        var quadrupled = PlanetLayers.GetFractionLetThroughByCarbonDioxide(4 * PlanetAir.FirstCarbonDioxide);

        Assert.Equal(1, PlanetLayers.GetFractionLetThroughByCarbonDioxide(0));
        Assert.Equal(1, PlanetLayers.GetFractionLetThroughByCarbonDioxide(-5));
        Assert.Equal(quadrupled / doubled, doubled / first, 0.001f);
        Assert.True(doubled < first);
    }

    [Fact]
    public void WetterAirLetsLessThrough()
    {
        Assert.Equal(1, PlanetLayers.GetFractionLetThroughByWater(0));
        Assert.True(PlanetLayers.GetFractionLetThroughByWater(20) < PlanetLayers.GetFractionLetThroughByWater(5));
        Assert.True(PlanetLayers.GetFractionAbsorbed(1, 20, 0) > PlanetLayers.GetFractionAbsorbed(1, 5, 0));
        Assert.True(PlanetLayers.GetFractionAbsorbed(0.5f, 5, 0) > PlanetLayers.GetFractionAbsorbed(1, 5, 0));
    }

    [Fact]
    public void CloudsLetLessThrough()
    {
        Assert.True(PlanetLayers.GetFractionAbsorbed(1, 5, 1) > PlanetLayers.GetFractionAbsorbed(1, 5, 0.5f));
        Assert.True(PlanetLayers.GetFractionAbsorbed(1, 5, 0.5f) > PlanetLayers.GetFractionAbsorbed(1, 5, 0));
        Assert.Equal(0, PlanetLayers.GetFractionAbsorbed(1, 0, 0));
    }
}
