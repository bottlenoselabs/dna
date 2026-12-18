// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetCloudsTests
{
    [Fact]
    public void DryAirHasFewClouds()
    {
        Assert.Equal(0, PlanetClouds.GetCover(0, 20));
        Assert.InRange(PlanetClouds.GetCover(3, 20), 0.05f, 0.1f);
    }

    [Fact]
    public void FullAirIsOvercast()
    {
        Assert.Equal(1, PlanetClouds.GetCover(20, 20));
        Assert.Equal(1, PlanetClouds.GetCover(25, 20));
    }

    [Fact]
    public void FullerAirHasMoreClouds()
    {
        var previous = 0f;
        for (var moisture = 5; moisture <= 20; moisture++)
        {
            var clouds = PlanetClouds.GetCover(moisture, 20);
            Assert.True(clouds > previous, $"{moisture} mm in air that holds 20 mm has {clouds} clouds.");
            previous = clouds;
        }
    }

    [Fact]
    public void ColderAirIsFullerSoCloudier()
    {
        Assert.True(PlanetClouds.GetCover(10, 0, 0) > PlanetClouds.GetCover(10, 20, 0));
        Assert.True(PlanetClouds.GetCover(10, 20, 1) > PlanetClouds.GetCover(10, 20, 0));
    }
}
