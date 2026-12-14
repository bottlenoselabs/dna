// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
[CollectionDefinition(nameof(Planet), DisableParallelization = true)]
public sealed class PlanetTests : IDisposable
{
    public PlanetTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
    }

    public void Dispose()
    {
        Memory.Shutdown();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(uint.MaxValue)]
    public void APlanetHasLandAndMoreSea(uint seed)
    {
        var planet = Planet.Create(seed);

        var heights = planet.Heights.AsSpan().ToArray();

        Assert.Equal(PlanetGrid.CellCount, heights.Length);
        Assert.Equal(0, heights.Min());
        Assert.Equal(1, heights.Max());
        Assert.InRange(heights.Count(static height => height == 0) / (float)heights.Length, 0.61f, 0.63f);
        planet.Destroy();
    }

    [Fact]
    public void TheSameSeedMakesTheSamePlanet()
    {
        var first = Planet.Create(5);
        var same = Planet.Create(5);
        var other = Planet.Create(6);

        Assert.True(first.Heights.AsSpan().SequenceEqual(same.Heights.AsSpan()));
        Assert.False(first.Heights.AsSpan().SequenceEqual(other.Heights.AsSpan()));
        first.Destroy();
        same.Destroy();
        other.Destroy();
    }
}
