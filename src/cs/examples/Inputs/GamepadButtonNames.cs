// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Examples.Inputs;

internal static class GamepadButtonNames
{
    public static StringSpan Get(GamepadButton button)
    {
        return button switch
        {
            GamepadButton.South => "South"u8,
            GamepadButton.East => "East"u8,
            GamepadButton.West => "West"u8,
            GamepadButton.North => "North"u8,
            GamepadButton.LeftShoulder => "LeftShoulder"u8,
            GamepadButton.RightShoulder => "RightShoulder"u8,
            GamepadButton.LeftTrigger => "LeftTrigger"u8,
            GamepadButton.RightTrigger => "RightTrigger"u8,
            GamepadButton.LeftStick => "LeftStick"u8,
            GamepadButton.RightStick => "RightStick"u8,
            GamepadButton.Menu => "Menu"u8,
            GamepadButton.View => "View"u8,
            GamepadButton.UpArrow => "↑"u8,
            GamepadButton.DownArrow => "↓"u8,
            GamepadButton.LeftArrow => "←"u8,
            GamepadButton.RightArrow => "→"u8,
            _ => default
        };
    }
}
