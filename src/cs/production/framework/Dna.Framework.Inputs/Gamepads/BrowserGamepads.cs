// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static class BrowserGamepads
{
    private static GamepadSlots _connected;

    public static void Shutdown()
    {
        _connected = default;
    }

    [SupportedOSPlatform("browser")]
    public static void Read(bool isFocused)
    {
        Span<BrowserGamepad> gamepads = stackalloc BrowserGamepad[GamepadSlots.Length];
        fixed (BrowserGamepad* start = gamepads)
        {
            unsafe
            {
                Browser.ReadGamepads(start, gamepads.Length);
            }
        }

        for (var slot = 0; slot < gamepads.Length; slot++)
        {
            Update(slot, gamepads[slot], isFocused);
        }
    }

    internal static void Update(
        int slot,
        in BrowserGamepad gamepad,
        bool isFocused)
    {
        var wasConnected = _connected[slot];
        var isConnected = gamepad.IsConnected != 0;
        _connected[slot] = isConnected;
        if (!isConnected)
        {
            if (wasConnected)
            {
                Input.RemoveGamepad(slot + 1);
            }

            return;
        }

        if (!wasConnected)
        {
            Input.AddGamepad(slot + 1);
        }

        var reading = default(GamepadReading);
        if (isFocused)
        {
            ReadGamepad(gamepad, out reading);
        }

        Input.UpdateGamepad(slot + 1, reading);
    }

    internal static void ReadGamepad(in BrowserGamepad gamepad, out GamepadReading reading)
    {
        reading = new GamepadReading
        {
            LeftStick = new Vector2(gamepad.LeftStickRight, 0 - gamepad.LeftStickDown),
            RightStick = new Vector2(gamepad.RightStickRight, 0 - gamepad.RightStickDown),
            LeftTrigger = gamepad.LeftTrigger,
            RightTrigger = gamepad.RightTrigger
        };
        var held = gamepad.Buttons;
        ref var buttons = ref reading.Buttons;
        ReadButton(ref buttons, GamepadButton.South, held, BrowserGamepadButtons.South);
        ReadButton(ref buttons, GamepadButton.East, held, BrowserGamepadButtons.East);
        ReadButton(ref buttons, GamepadButton.West, held, BrowserGamepadButtons.West);
        ReadButton(ref buttons, GamepadButton.North, held, BrowserGamepadButtons.North);
        ReadButton(ref buttons, GamepadButton.LeftShoulder, held, BrowserGamepadButtons.LeftShoulder);
        ReadButton(ref buttons, GamepadButton.RightShoulder, held, BrowserGamepadButtons.RightShoulder);
        ReadButton(ref buttons, GamepadButton.LeftStick, held, BrowserGamepadButtons.LeftStick);
        ReadButton(ref buttons, GamepadButton.RightStick, held, BrowserGamepadButtons.RightStick);
        ReadButton(ref buttons, GamepadButton.Menu, held, BrowserGamepadButtons.Menu);
        ReadButton(ref buttons, GamepadButton.View, held, BrowserGamepadButtons.View);
        ReadButton(ref buttons, GamepadButton.UpArrow, held, BrowserGamepadButtons.UpArrow);
        ReadButton(ref buttons, GamepadButton.DownArrow, held, BrowserGamepadButtons.DownArrow);
        ReadButton(ref buttons, GamepadButton.LeftArrow, held, BrowserGamepadButtons.LeftArrow);
        ReadButton(ref buttons, GamepadButton.RightArrow, held, BrowserGamepadButtons.RightArrow);
    }

    private static void ReadButton(
        ref InputButtons buttons,
        GamepadButton button,
        BrowserGamepadButtons held,
        BrowserGamepadButtons wanted)
    {
        if ((held & wanted) != 0)
        {
            buttons.Hold((int)button);
        }
    }
}
