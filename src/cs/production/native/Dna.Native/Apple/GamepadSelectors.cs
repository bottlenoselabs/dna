// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

namespace bottlenoselabs.Dna.Native;

internal static class GamepadSelectors
{
    public static readonly nint Controllers = ObjectiveC.Selector("controllers"u8);

    public static readonly nint SetShouldMonitorBackgroundEvents = ObjectiveC.Selector("setShouldMonitorBackgroundEvents:"u8);

    public static readonly nint ObjectAtIndex = ObjectiveC.Selector("objectAtIndex:"u8);

    public static readonly nint ContainsObject = ObjectiveC.Selector("containsObject:"u8);

    public static readonly nint Count = ObjectiveC.Selector("count"u8);

    public static readonly nint ExtendedGamepad = ObjectiveC.Selector("extendedGamepad"u8);

    public static readonly nint IsPressed = ObjectiveC.Selector("isPressed"u8);

    public static readonly nint Value = ObjectiveC.Selector("value"u8);

    public static readonly nint XAxis = ObjectiveC.Selector("xAxis"u8);

    public static readonly nint YAxis = ObjectiveC.Selector("yAxis"u8);

    public static readonly nint Up = ObjectiveC.Selector("up"u8);

    public static readonly nint Down = ObjectiveC.Selector("down"u8);

    public static readonly nint Left = ObjectiveC.Selector("left"u8);

    public static readonly nint Right = ObjectiveC.Selector("right"u8);

    public static readonly nint DirectionalPad = ObjectiveC.Selector("dpad"u8);

    public static readonly nint ButtonA = ObjectiveC.Selector("buttonA"u8);

    public static readonly nint ButtonB = ObjectiveC.Selector("buttonB"u8);

    public static readonly nint ButtonX = ObjectiveC.Selector("buttonX"u8);

    public static readonly nint ButtonY = ObjectiveC.Selector("buttonY"u8);

    public static readonly nint ButtonMenu = ObjectiveC.Selector("buttonMenu"u8);

    public static readonly nint ButtonOptions = ObjectiveC.Selector("buttonOptions"u8);

    public static readonly nint LeftShoulder = ObjectiveC.Selector("leftShoulder"u8);

    public static readonly nint RightShoulder = ObjectiveC.Selector("rightShoulder"u8);

    public static readonly nint LeftTrigger = ObjectiveC.Selector("leftTrigger"u8);

    public static readonly nint RightTrigger = ObjectiveC.Selector("rightTrigger"u8);

    public static readonly nint LeftThumbstick = ObjectiveC.Selector("leftThumbstick"u8);

    public static readonly nint RightThumbstick = ObjectiveC.Selector("rightThumbstick"u8);

    public static readonly nint LeftThumbstickButton = ObjectiveC.Selector("leftThumbstickButton"u8);

    public static readonly nint RightThumbstickButton = ObjectiveC.Selector("rightThumbstickButton"u8);
}
