// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Globalization;
using System.Text;

namespace bottlenoselabs.Dna.Studio.Plugin.Tests;

[Collection(nameof(World))]
public sealed class StudioEntitySearchTests : IDisposable
{
    private readonly World _world;
    private readonly Entity _full;
    private readonly Entity _hungry;
    private readonly Entity _otherHungry;

    public StudioEntitySearchTests()
    {
        TestMemory.InitializeShared();
        _world = World.Create("Test"u8);
        _full = _world.CreateEntity().Set(default(TestPlace));
        _hungry = _world.CreateEntity().Set(default(TestPlace)).Set(default(TestHungry));
        _otherHungry = _world.CreateEntity().Set(default(TestPlace)).Set(default(TestHungry));
    }

    public void Dispose()
    {
        _world.Destroy();
    }

    [Theory]
    [InlineData("TestHungry")]
    [InlineData("hungry")]
    [InlineData(" Hung ")]
    public void WhenAComponentIsSearched_ThenTheEntitiesThatHaveItAreFound(string text)
    {
        Assert.Equal([_hungry, _otherHungry], Find(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("#")]
    [InlineData("Test")]
    [InlineData("Place")]
    public void WhenTheSearchFitsEachEntity_ThenAllAreFound(string text)
    {
        Assert.Equal([_full, _hungry, _otherHungry], Find(text));
    }

    [Theory]
    [InlineData("#{0}")]
    [InlineData("{0}")]
    [InlineData(" #{0} ")]
    public void WhenANumberIsSearched_ThenOnlyThatEntityIsFound(string format)
    {
        var text = string.Format(CultureInfo.InvariantCulture, format, _otherHungry.Slot);

        Assert.Equal([_otherHungry], Find(text));
    }

    [Theory]
    [InlineData("Full")]
    [InlineData("#123456")]
    [InlineData("99999999999999999999")]
    [InlineData("1Hungry")]
    public void WhenNothingFitsTheSearch_ThenNoneAreFound(string text)
    {
        Assert.Empty(Find(text));
    }

    [Fact]
    public void GivenNumbersThatStartAlike_WhenTheShortestIsSearched_ThenOnlyThatEntityIsFound()
    {
        for (var i = 0; i < _hungry.Slot * 10; i++)
        {
            _ = _world.CreateEntity().Set(default(TestPlace));
        }

        var found = Find($"{_hungry.Slot}");

        Assert.Equal([_hungry], found);
    }

    private List<Entity> Find(string text)
    {
        var search = new StudioEntitySearch(Encoding.UTF8.GetBytes(text));
        var found = new List<Entity>();
        for (var i = 0; i < _world.TableCount; i++)
        {
            found.AddRange(search.Find(_world, _world.GetTable(i)));
        }

        return found;
    }
}
