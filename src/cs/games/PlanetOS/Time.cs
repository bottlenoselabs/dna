// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Games.PlanetOS;

internal static class Time
{
    public const int SecondsPerDay = 10;

    private const int NormalSpeed = 1;
    private const int FastSpeed = 5;
    private const int FasterSpeed = 60;
    private const int FastestSpeed = 240;
    private const int SpeedCount = 4;

    public static GameClock CreateClock()
    {
        return new GameClock(Climate.StepsPerDay / SecondsPerDay);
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

    public static ReadOnlySpan<byte> GetSpeedName(in GameClock clock)
    {
        return GetSpeedIndex(clock) switch
        {
            0 => "Normal"u8,
            1 => "Fast"u8,
            2 => "Faster"u8,
            _ => "Fastest"u8
        };
    }

    public static void ChangeSpeed(ref GameClock clock, int change)
    {
        var index = (GetSpeedIndex(clock) + change + SpeedCount) % SpeedCount;
        clock.Speed = index switch
        {
            0 => NormalSpeed,
            1 => FastSpeed,
            2 => FasterSpeed,
            _ => FastestSpeed
        };
    }

    public static void ResetSpeed(ref GameClock clock)
    {
        clock.Speed = NormalSpeed;
    }

    private static int GetSpeedIndex(in GameClock clock)
    {
        if (clock.Speed < FastSpeed)
        {
            return 0;
        }

        if (clock.Speed < FasterSpeed)
        {
            return 1;
        }

        return clock.Speed < FastestSpeed ? 2 : 3;
    }
}
