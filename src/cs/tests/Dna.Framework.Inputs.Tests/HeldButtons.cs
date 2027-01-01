// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Framework.Tests;

internal static class HeldButtons
{
    public static GamepadButton[] Get(in GamepadReading reading)
    {
        var held = new List<GamepadButton>();
        foreach (var button in Enum.GetValues<GamepadButton>())
        {
            if (reading.Buttons.IsHeld((int)button))
            {
                held.Add(button);
            }
        }

        return [.. held];
    }
}
