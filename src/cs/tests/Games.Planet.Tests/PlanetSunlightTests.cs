// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetSunlightTests
{
    private const float QuarterTurn = MathF.PI / 2;
    private const float Tilt = 0.4f;

    [Fact]
    public void ThePolesAreDarkInWinterAndBrightInSummer()
    {
        Assert.Equal(0, PlanetSunlight.GetAverageOfDay(QuarterTurn, -Tilt), 0.01f);
        Assert.Equal(0, PlanetSunlight.GetAverageOfDay(-QuarterTurn, Tilt), 0.01f);
        Assert.True(PlanetSunlight.GetAverageOfDay(QuarterTurn, Tilt) > PlanetSunlight.GetAverageOfDay(0, Tilt));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.2f)]
    [InlineData(Tilt)]
    public void ThePlanetAsAWholeGetsTheSameSunlightAllYear(float latitudeUnderSun)
    {
        const int bandCount = 2000;
        var sum = 0.0;
        for (var band = 0; band < bandCount; band++)
        {
            var latitude = MathF.Asin((((band + 0.5f) / bandCount) * 2) - 1);
            sum += PlanetSunlight.GetAverageOfDay(latitude, latitudeUnderSun);
        }

        Assert.Equal(1361.0 / 4, sum / bandCount, 0.5);
    }
}
