// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal struct PlanetView
{
    public bool IsTemperatureShown;
    public bool AreCloudsShown;
    public bool IsWindShown;
    public bool AreGrazersShown;

    public static PlanetView CreateDefault()
    {
        return new PlanetView
        {
            AreCloudsShown = true,
            AreGrazersShown = true
        };
    }

    public void Handle(in InputEvent inputEvent)
    {
        if (inputEvent.Type != InputEventType.KeyDown)
        {
            return;
        }

        switch (inputEvent.Key)
        {
            case Key.T:
                IsTemperatureShown = !IsTemperatureShown;
                break;
            case Key.C:
                AreCloudsShown = !AreCloudsShown;
                break;
            case Key.W:
                IsWindShown = !IsWindShown;
                break;
            case Key.G:
                AreGrazersShown = !AreGrazersShown;
                break;
        }
    }
}
