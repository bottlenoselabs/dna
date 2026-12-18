// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet.Tests;

public sealed class PlanetViewTests
{
    [Fact]
    public void ThePlanetStartsWithItsCloudsAndGrazersAndNothingElse()
    {
        var view = PlanetView.CreateDefault();

        Assert.False(view.IsTemperatureShown);
        Assert.True(view.AreCloudsShown);
        Assert.False(view.IsWindShown);
        Assert.True(view.AreGrazersShown);
    }

    [Fact]
    public void KeysShowAndHideTheLayers()
    {
        var view = PlanetView.CreateDefault();

        view.Handle(Press(Key.T));
        view.Handle(Press(Key.C));
        view.Handle(Press(Key.W));
        view.Handle(Press(Key.G));

        Assert.True(view.IsTemperatureShown);
        Assert.False(view.AreCloudsShown);
        Assert.True(view.IsWindShown);
        Assert.False(view.AreGrazersShown);

        view.Handle(Press(Key.W));
        Assert.False(view.IsWindShown);
    }

    [Fact]
    public void ReleasingAKeyChangesNothing()
    {
        var view = PlanetView.CreateDefault();
        var release = new InputEvent
        {
            Type = InputEventType.KeyUp,
            Key = Key.W
        };

        view.Handle(release);

        Assert.False(view.IsWindShown);
    }

    private static InputEvent Press(Key key)
    {
        return new InputEvent
        {
            Type = InputEventType.KeyDown,
            Key = key
        };
    }
}
