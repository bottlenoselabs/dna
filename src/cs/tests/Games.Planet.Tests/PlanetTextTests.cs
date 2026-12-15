// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

[Collection(nameof(Planet))]
public sealed class PlanetTextTests : IDisposable
{
    private readonly PlanetText _text;

    public PlanetTextTests()
    {
        Assert.False(Memory.Initialize(new MemoryOptions()).IsError);
        _text = PlanetText.Create();
    }

    public void Dispose()
    {
        _text.Destroy();
        Memory.Shutdown();
    }

    [Fact]
    public void EachCharacterGoesInTheNextColumnAndSpacesAreLeftOut()
    {
        _text.Write(
            2,
            3,
            "A 1°C"u8);

        Assert.Equal(4, _text.Characters.Length);
        Assert.Equal("  A 1°C", PlanetTextReader.ReadRow(_text, 3));
    }

    [Fact]
    public void TextBeyondTheCapacityIsLeftOut()
    {
        for (var row = 0; row < 100; row++)
        {
            _text.Write(
                0,
                row,
                "ABCDEFGHIJ"u8);
        }

        Assert.Equal(PlanetText.Capacity, _text.Characters.Length);
        _text.Clear();
        Assert.Equal(0, _text.Characters.Length);
    }
}
