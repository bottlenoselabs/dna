// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.Versioning;

namespace bottlenoselabs.Dna.Framework;

[SupportedOSPlatform("macos")]
internal static class AppleGamepads
{
    private static nint _controllerClass;
    private static AppleGamepadSlots _slots;

    public static void Initialize()
    {
        if (!ObjectiveC.LoadFramework("/System/Library/Frameworks/GameController.framework/GameController"u8))
        {
            Log.Warning("Gamepads can't be used, because GameController couldn't be loaded."u8);
            return;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        var controllerClass = ObjectiveC.Class("GCController"u8);
        ObjectiveC.SendVoid(controllerClass, GamepadSelectors.SetShouldMonitorBackgroundEvents, 1);
        _ = ObjectiveC.Send(controllerClass, GamepadSelectors.Controllers);
        ObjectiveC.PopAutoreleasePool(pool);
        Volatile.Write(ref _controllerClass, controllerClass);
    }

    public static void Shutdown()
    {
        Volatile.Write(ref _controllerClass, 0);
        for (var i = 0; i < AppleGamepadSlots.Length; i++)
        {
            Objects.Release(_slots[i]);
            _slots[i] = 0;
        }
    }

    public static void Read(bool isFocused)
    {
        var controllerClass = Volatile.Read(ref _controllerClass);
        if (controllerClass == 0)
        {
            return;
        }

        var pool = ObjectiveC.PushAutoreleasePool();
        ReadControllers(ObjectiveC.Send(controllerClass, GamepadSelectors.Controllers), isFocused);
        ObjectiveC.PopAutoreleasePool(pool);
    }

    internal static void ReadControllers(nint controllers, bool isFocused)
    {
        RemoveMissing(controllers);
        AddNew(controllers);
        for (var i = 0; i < AppleGamepadSlots.Length; i++)
        {
            if (_slots[i] == 0)
            {
                continue;
            }

            var reading = default(GamepadReading);
            if (isFocused)
            {
                ReadController(_slots[i], out reading);
            }

            Input.UpdateGamepad(i + 1, reading);
        }
    }

    internal static void ReadController(nint controller, out GamepadReading reading)
    {
        var gamepad = ObjectiveC.Send(controller, GamepadSelectors.ExtendedGamepad);
        reading = new GamepadReading
        {
            LeftStick = ReadStick(gamepad, GamepadSelectors.LeftThumbstick),
            RightStick = ReadStick(gamepad, GamepadSelectors.RightThumbstick),
            LeftTrigger = ReadValue(gamepad, GamepadSelectors.LeftTrigger),
            RightTrigger = ReadValue(gamepad, GamepadSelectors.RightTrigger)
        };
        ref var buttons = ref reading.Buttons;
        ReadButton(ref buttons, GamepadButton.South, gamepad, GamepadSelectors.ButtonA);
        ReadButton(ref buttons, GamepadButton.East, gamepad, GamepadSelectors.ButtonB);
        ReadButton(ref buttons, GamepadButton.West, gamepad, GamepadSelectors.ButtonX);
        ReadButton(ref buttons, GamepadButton.North, gamepad, GamepadSelectors.ButtonY);
        ReadButton(ref buttons, GamepadButton.LeftShoulder, gamepad, GamepadSelectors.LeftShoulder);
        ReadButton(ref buttons, GamepadButton.RightShoulder, gamepad, GamepadSelectors.RightShoulder);
        ReadButton(ref buttons, GamepadButton.LeftStick, gamepad, GamepadSelectors.LeftThumbstickButton);
        ReadButton(ref buttons, GamepadButton.RightStick, gamepad, GamepadSelectors.RightThumbstickButton);
        ReadButton(ref buttons, GamepadButton.Menu, gamepad, GamepadSelectors.ButtonMenu);
        ReadButton(ref buttons, GamepadButton.View, gamepad, GamepadSelectors.ButtonOptions);
        var directionalPad = ObjectiveC.Send(gamepad, GamepadSelectors.DirectionalPad);
        ReadButton(ref buttons, GamepadButton.UpArrow, directionalPad, GamepadSelectors.Up);
        ReadButton(ref buttons, GamepadButton.DownArrow, directionalPad, GamepadSelectors.Down);
        ReadButton(ref buttons, GamepadButton.LeftArrow, directionalPad, GamepadSelectors.Left);
        ReadButton(ref buttons, GamepadButton.RightArrow, directionalPad, GamepadSelectors.Right);
    }

    private static void RemoveMissing(nint controllers)
    {
        for (var i = 0; i < AppleGamepadSlots.Length; i++)
        {
            var controller = _slots[i];
            if (controller == 0 || ObjectiveC.SendByte(controllers, GamepadSelectors.ContainsObject, controller) != 0)
            {
                continue;
            }

            Objects.Release(controller);
            _slots[i] = 0;
            Input.RemoveGamepad(i + 1);
        }
    }

    private static void AddNew(nint controllers)
    {
        var count = ObjectiveC.Send(controllers, GamepadSelectors.Count);
        for (nint i = 0; i < count; i++)
        {
            var controller = ObjectiveC.Send(controllers, GamepadSelectors.ObjectAtIndex, i);
            var isGamepad = ObjectiveC.Send(controller, GamepadSelectors.ExtendedGamepad) != 0;
            var freeSlot = FindSlot(0);
            if (isGamepad && freeSlot >= 0 && FindSlot(controller) < 0)
            {
                _slots[freeSlot] = Objects.Retain(controller);
                Input.AddGamepad(freeSlot + 1);
            }
        }
    }

    private static int FindSlot(nint controller)
    {
        for (var i = 0; i < AppleGamepadSlots.Length; i++)
        {
            if (_slots[i] == controller)
            {
                return i;
            }
        }

        return -1;
    }

    private static Vector2 ReadStick(nint gamepad, nint selector)
    {
        var stick = ObjectiveC.Send(gamepad, selector);
        return new Vector2(ReadValue(stick, GamepadSelectors.XAxis), ReadValue(stick, GamepadSelectors.YAxis));
    }

    private static float ReadValue(nint parent, nint selector)
    {
        return ObjectiveC.SendFloat(ObjectiveC.Send(parent, selector), GamepadSelectors.Value);
    }

    private static void ReadButton(
        ref InputButtons buttons,
        GamepadButton button,
        nint parent,
        nint selector)
    {
        if (ObjectiveC.SendByte(ObjectiveC.Send(parent, selector), GamepadSelectors.IsPressed) != 0)
        {
            buttons.Hold((int)button);
        }
    }
}
