// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.Planet;

internal static class PlanetTime
{
    public const int SecondsPerDay = 10;

    private const int NormalSpeed = 1;
    private const int FastSpeed = 5;
    private const int FasterSpeed = 60;
    private const int FastestSpeed = 240;

    public static GameClock CreateClock()
    {
        return new GameClock(PlanetClimate.StepsPerDay / SecondsPerDay);
    }

    public static void Handle(ref GameClock clock, in InputEvent inputEvent)
    {
        if (inputEvent.Type != InputEventType.KeyDown)
        {
            return;
        }

        switch (inputEvent.Key)
        {
            case Key.Space:
                clock.IsPaused = !clock.IsPaused;
                break;
            case Key.Digit1:
                clock.Speed = NormalSpeed;
                break;
            case Key.Digit2:
                clock.Speed = FastSpeed;
                break;
            case Key.Digit3:
                clock.Speed = FasterSpeed;
                break;
            case Key.Digit4:
                clock.Speed = FastestSpeed;
                break;
        }
    }
}
