// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetWindTests
{
    private static readonly Vector3 SunAtTheEquator = Vector3.UnitX;
    private static readonly Vector3 SunInNorthernSummer = Vector3.Normalize(new Vector3(1, 0.4f, 0));

    [Fact]
    public void TradeWindsBlowWestAndTowardTheEquator()
    {
        var north = GetCirculation(15, 0, out _);
        var south = GetCirculation(-15, 0, out _);

        Assert.True(north.East < -1 && north.North < -0.5f, $"{north}");
        Assert.True(south.East < -1 && south.North > 0.5f, $"{south}");
    }

    [Fact]
    public void WesterliesBlowEastAndTowardThePoles()
    {
        var north = GetCirculation(45, 0, out _);
        var south = GetCirculation(-45, 0, out _);

        Assert.True(north.East > 1 && north.North > 0.5f, $"{north}");
        Assert.True(south.East > 1 && south.North < -0.5f, $"{south}");
    }

    [Fact]
    public void TheRisingAirFollowsTheSunPartOfTheWay()
    {
        var latitudeUnderSun = Maths.Asin(SunInNorthernSummer.Y);
        var latitudeOfRisingAir = PlanetWind.GetLatitudeOfRisingAir(SunInNorthernSummer);

        Assert.Equal(0, PlanetWind.GetLatitudeOfRisingAir(SunAtTheEquator));
        Assert.InRange(latitudeOfRisingAir, latitudeUnderSun * 0.2f, latitudeUnderSun * 0.6f);
        Assert.True(GetCirculation(2, 0, out _).North < 0);
        Assert.True(GetCirculation(2, latitudeOfRisingAir, out _).North > 0);
    }

    [Fact]
    public void RainStartsSoonerWhereTheAirRisesThanWhereItSinks()
    {
        _ = GetCirculation(0, 0, out var whereItRises);
        _ = GetCirculation(30, 0, out var whereItSinks);

        Assert.True(whereItRises < whereItSinks - 0.2f);
    }

    [Theory]
    [InlineData(45, 1)]
    [InlineData(-45, -1)]
    public void WindBlowsTowardWarmthAndTurnsWithThePlanetsSpin(float latitude, float sideTurnedTo)
    {
        var center = GetCenter(latitude);
        var place = CreatePlace(center);
        var towardWarmth = place.North * 1e-5f;

        var wind = PlanetWind.GetWindFromHeat(center, towardWarmth, false);

        Assert.True(Vector3.Dot(wind, place.North) > 0);
        Assert.True(Vector3.Dot(wind, place.East) * sideTurnedTo > Vector3.Dot(wind, place.North));
    }

    [Fact]
    public void AtTheEquatorWindBlowsStraightTowardWarmth()
    {
        var center = GetCenter(0);
        var place = CreatePlace(center);

        var wind = PlanetWind.GetWindFromHeat(center, place.North * 1e-6f, false);

        Assert.True(Vector3.Dot(Vector3.Normalize(wind), place.North) > 0.999f);
    }

    [Fact]
    public void OverLandWindBlowsMoreStraightTowardWarmthThanOverTheSea()
    {
        var center = GetCenter(45);
        var place = CreatePlace(center);
        var towardWarmth = place.North * 1e-5f;

        var overLand = Vector3.Normalize(PlanetWind.GetWindFromHeat(center, towardWarmth, true));
        var overSea = Vector3.Normalize(PlanetWind.GetWindFromHeat(center, towardWarmth, false));

        Assert.True(Vector3.Dot(overLand, place.North) > Vector3.Dot(overSea, place.North) + 0.1f);
    }

    [Fact]
    public void NoWindIsFasterThanTheFastest()
    {
        var wind = new Vector3(0, 30, 40);

        var limited = PlanetWind.GetNoFasterThanFastest(wind);

        Assert.Equal(PlanetWind.FastestWind, limited.Length(), 0.001f);
        Assert.Equal(Vector3.Normalize(wind), Vector3.Normalize(limited));
    }

    private static (float East, float North) GetCirculation(
        float latitude,
        float latitudeOfRisingAir,
        out float rainStartsAt)
    {
        var place = CreatePlace(GetCenter(latitude));
        var wind = PlanetWind.GetCirculation(place, latitudeOfRisingAir, out rainStartsAt);
        return (Vector3.Dot(wind, place.East), Vector3.Dot(wind, place.North));
    }

    private static Vector3 GetCenter(float latitude)
    {
        var radians = latitude * MathF.PI / 180;
        return new Vector3(MathF.Cos(radians), MathF.Sin(radians), 0.001f);
    }

    private static PlanetWindPlace CreatePlace(Vector3 center)
    {
        Span<Vector3> centers = [Vector3.Normalize(center), Vector3.Normalize(center + new Vector3(0, 0, 0.01f)), Vector3.Normalize(center - new Vector3(0, 0, 0.01f)), Vector3.Normalize(center - new Vector3(0, 0.01f, 0)), Vector3.Normalize(center + new Vector3(0, 0.01f, 0))];
        var neighbors = new PlanetNeighbors
        {
            Left = 1,
            Right = 2,
            Below = 3,
            Above = 4
        };
        return PlanetWindPlace.Create(centers, 0, neighbors);
    }
}
