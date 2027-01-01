// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

internal static class WindowsGamepads
{
    internal static delegate* unmanaged<uint, XInputState*, uint> GetState;

    private const uint Success = 0;
    private const float StickEdge = short.MaxValue;
    private const float TriggerEnd = byte.MaxValue;

    private static readonly TimeSpan TimePerCheck = TimeSpan.FromTicks(TimeSpan.TicksPerSecond / 2);

    private static WindowsGamepadSlots _connected;
    private static int _nextSlotToCheck;
    private static long _checkedAt;

    public static bool IsAvailable => GetState != null;

    [SupportedOSPlatform("windows")]
    public static void Initialize()
    {
        var library = WindowsLibraries.Open("xinput1_4.dll"u8);
        if (library != 0)
        {
            fixed (byte* getState = "XInputGetState\0"u8)
            {
                unsafe
                {
                    GetState = (delegate* unmanaged<uint, XInputState*, uint>)Kernel32.FindFunction(library, getState);
                }
            }
        }

        if (!IsAvailable)
        {
            Log.Warning("Gamepads can't be used, because XInput couldn't be loaded."u8);
        }
    }

    public static void Shutdown()
    {
        GetState = null;
        _connected = default;
        _nextSlotToCheck = 0;
        _checkedAt = 0;
    }

    public static void Read(bool isFocused, long timestamp)
    {
        if (!IsAvailable)
        {
            return;
        }

        var isTimeToCheck = TryChooseSlotToCheck(timestamp, out var slotToCheck);
        for (var slot = 0; slot < WindowsGamepadSlots.Length; slot++)
        {
            var isToCheck = isTimeToCheck && slot == slotToCheck;
            if (!_connected[slot] && !isToCheck)
            {
                continue;
            }

            XInputState state;
            uint result;
            unsafe
            {
                result = GetState((uint)slot, &state);
            }

            if (result == Success)
            {
                Update(slot, state.Gamepad, isFocused);
            }
            else
            {
                Remove(slot);
            }
        }
    }

    internal static bool TryChooseSlotToCheck(long timestamp, out int slot)
    {
        slot = 0;
        if (_checkedAt != 0 && Stopwatch.GetElapsedTime(_checkedAt, timestamp) < TimePerCheck)
        {
            return false;
        }

        _checkedAt = timestamp;
        for (var i = 0; i < WindowsGamepadSlots.Length; i++)
        {
            slot = (_nextSlotToCheck + i) % WindowsGamepadSlots.Length;
            if (!_connected[slot])
            {
                _nextSlotToCheck = slot + 1;
                return true;
            }
        }

        return false;
    }

    internal static void Update(
        int slot,
        in XInputGamepad gamepad,
        bool isFocused)
    {
        if (!_connected[slot])
        {
            _connected[slot] = true;
            Input.AddGamepad(slot + 1);
        }

        var reading = default(GamepadReading);
        if (isFocused)
        {
            ReadGamepad(gamepad, out reading);
        }

        Input.UpdateGamepad(slot + 1, reading);
    }

    internal static void Remove(int slot)
    {
        if (_connected[slot])
        {
            _connected[slot] = false;
            Input.RemoveGamepad(slot + 1);
        }
    }

    internal static void ReadGamepad(in XInputGamepad gamepad, out GamepadReading reading)
    {
        reading = new GamepadReading
        {
            LeftStick = new Vector2(gamepad.LeftStickX, gamepad.LeftStickY) / StickEdge,
            RightStick = new Vector2(gamepad.RightStickX, gamepad.RightStickY) / StickEdge,
            LeftTrigger = gamepad.LeftTrigger / TriggerEnd,
            RightTrigger = gamepad.RightTrigger / TriggerEnd
        };
        var held = gamepad.Buttons;
        ref var buttons = ref reading.Buttons;
        ReadButton(ref buttons, GamepadButton.South, held, XInputButtons.A);
        ReadButton(ref buttons, GamepadButton.East, held, XInputButtons.B);
        ReadButton(ref buttons, GamepadButton.West, held, XInputButtons.X);
        ReadButton(ref buttons, GamepadButton.North, held, XInputButtons.Y);
        ReadButton(ref buttons, GamepadButton.LeftShoulder, held, XInputButtons.LeftShoulder);
        ReadButton(ref buttons, GamepadButton.RightShoulder, held, XInputButtons.RightShoulder);
        ReadButton(ref buttons, GamepadButton.LeftStick, held, XInputButtons.LeftStick);
        ReadButton(ref buttons, GamepadButton.RightStick, held, XInputButtons.RightStick);
        ReadButton(ref buttons, GamepadButton.Menu, held, XInputButtons.Start);
        ReadButton(ref buttons, GamepadButton.View, held, XInputButtons.Back);
        ReadButton(ref buttons, GamepadButton.UpArrow, held, XInputButtons.Up);
        ReadButton(ref buttons, GamepadButton.DownArrow, held, XInputButtons.Down);
        ReadButton(ref buttons, GamepadButton.LeftArrow, held, XInputButtons.Left);
        ReadButton(ref buttons, GamepadButton.RightArrow, held, XInputButtons.Right);
    }

    private static void ReadButton(
        ref InputButtons buttons,
        GamepadButton button,
        XInputButtons held,
        XInputButtons wanted)
    {
        if ((held & wanted) != 0)
        {
            buttons.Hold((int)button);
        }
    }
}
