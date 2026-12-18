// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class LayersTests
{
    private const float KelvinAtZeroCelsius = 273.15f;

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, Layers.Count)]
    [InlineData(0.5f, Layers.Count / 3f)]
    public void LayersThatAbsorbPartOfTheHeatAreLikeFewerWholeLayers(
        float fractionAbsorbed,
        float wholeLayers)
    {
        Assert.Equal(wholeLayers, Layers.GetWholeLayers(fractionAbsorbed), 0.0001f);
    }

    [Fact]
    public void TwoLayersThatAbsorbAllTheHeatAreTheBooksTwoLayerModel()
    {
        var surface = Layers.GetTemperatureGivingOff(714);

        var layers = Layers.GetBalanced(surface, 1);

        Assert.Equal(335, surface + KelvinAtZeroCelsius, 0.5f);
        Assert.Equal(476, Layers.GetWattsGivenOff(layers.Lower), 0.5f);
        Assert.Equal(238, Layers.GetWattsGivenOff(layers.Upper), 0.5f);
        Assert.Equal(238, Layers.GetWattsToSpace(layers, surface, 1), 0.5f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0.52f)]
    [InlineData(0.1f)]
    public void ABalancedColumnLetsOutWhatTheWholeLayersSay(float fractionAbsorbed)
    {
        var layers = Layers.GetBalanced(15, fractionAbsorbed);
        var before = layers;

        var wattsOfSurface = Layers.Exchange(ref layers, 15, fractionAbsorbed);

        var toSpace = Layers.GetWattsToSpace(before, 15, fractionAbsorbed);
        var givenOffBySurface = Layers.GetWattsGivenOff(15);
        Assert.Equal(givenOffBySurface / (1 + Layers.GetWholeLayers(fractionAbsorbed)), toSpace, 0.1f);
        Assert.Equal(-toSpace, wattsOfSurface, 0.1f);
        Assert.Equal(before.Lower, layers.Lower, 0.0001f);
        Assert.Equal(before.Upper, layers.Upper, 0.0001f);
    }

    [Fact]
    public void ThinAirSettlesWithoutOvershooting()
    {
        var balanced = Layers.GetBalanced(30, 0.5f);
        var layers = Layers.GetBalanced(0, 0.5f);

        for (var step = 0; step < 100; step++)
        {
            _ = Layers.Exchange(ref layers, 30, 0.5f);
            Assert.True(layers.Lower <= balanced.Lower + 0.01f);
            Assert.True(layers.Upper <= balanced.Upper + 0.01f);
        }

        Assert.Equal(balanced.Lower, layers.Lower, 0.01f);
        Assert.Equal(balanced.Upper, layers.Upper, 0.01f);
    }

    [Fact]
    public void EachDoublingOfCarbonDioxideLetsThroughAboutTheSameShareLess()
    {
        var first = Layers.GetFractionLetThroughByCarbonDioxide(Air.FirstCarbonDioxide);
        var doubled = Layers.GetFractionLetThroughByCarbonDioxide(2 * Air.FirstCarbonDioxide);
        var quadrupled = Layers.GetFractionLetThroughByCarbonDioxide(4 * Air.FirstCarbonDioxide);

        Assert.Equal(1, Layers.GetFractionLetThroughByCarbonDioxide(0));
        Assert.Equal(1, Layers.GetFractionLetThroughByCarbonDioxide(-5));
        Assert.Equal(quadrupled / doubled, doubled / first, 0.001f);
        Assert.True(doubled < first);
    }

    [Fact]
    public void WetterAirLetsLessThrough()
    {
        Assert.Equal(1, Layers.GetFractionLetThroughByWater(0));
        Assert.True(Layers.GetFractionLetThroughByWater(20) < Layers.GetFractionLetThroughByWater(5));
        Assert.True(Layers.GetFractionAbsorbed(1, 20, 0) > Layers.GetFractionAbsorbed(1, 5, 0));
        Assert.True(Layers.GetFractionAbsorbed(0.5f, 5, 0) > Layers.GetFractionAbsorbed(1, 5, 0));
    }

    [Fact]
    public void CloudsLetLessThrough()
    {
        Assert.True(Layers.GetFractionAbsorbed(1, 5, 1) > Layers.GetFractionAbsorbed(1, 5, 0.5f));
        Assert.True(Layers.GetFractionAbsorbed(1, 5, 0.5f) > Layers.GetFractionAbsorbed(1, 5, 0));
        Assert.Equal(0, Layers.GetFractionAbsorbed(1, 0, 0));
    }
}
