// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using bottlenoselabs.Dna.Native;

namespace bottlenoselabs.Dna.Framework.Tests;

[SupportedOSPlatform("macos")]
public sealed partial class AppleGamepadsTests
{
    private readonly nint _controller;
    private readonly nint _gamepad;

    public AppleGamepadsTests()
    {
        Assert.SkipUnless(OperatingSystem.IsMacOS(), "GameController is only on a Mac.");
        Assert.True(ObjectiveC.LoadFramework("/System/Library/Frameworks/GameController.framework/GameController"u8));
        _controller = ObjectiveC.Send(ObjectiveC.Class("GCController"u8), ObjectiveC.Selector("controllerWithExtendedGamepad"u8));
        _gamepad = ObjectiveC.Send(_controller, GamepadSelectors.ExtendedGamepad);
        Assert.NotEqual(0, _gamepad);
    }

    [Fact]
    public void WhenNothingIsPressed_ThenTheReadingIsEmpty()
    {
        AppleGamepads.ReadController(_controller, out var reading);

        Assert.Equal(default, reading);
    }

    [Theory]
    [InlineData("buttonA", GamepadButton.South)]
    [InlineData("buttonB", GamepadButton.East)]
    [InlineData("buttonX", GamepadButton.West)]
    [InlineData("buttonY", GamepadButton.North)]
    [InlineData("leftShoulder", GamepadButton.LeftShoulder)]
    [InlineData("rightShoulder", GamepadButton.RightShoulder)]
    [InlineData("leftThumbstickButton", GamepadButton.LeftStick)]
    [InlineData("rightThumbstickButton", GamepadButton.RightStick)]
    [InlineData("buttonMenu", GamepadButton.Menu)]
    [InlineData("buttonOptions", GamepadButton.View)]
    public void WhenAButtonIsPressed_ThenOnlyItIsRead(string name, GamepadButton button)
    {
        SetFloat(ObjectiveC.Send(_gamepad, ObjectiveC.Selector(Encode(name))), ObjectiveC.Selector("setValue:"u8), 1);

        AppleGamepads.ReadController(_controller, out var reading);

        Assert.Equal([button], GetHeld(reading));
    }

    [Theory]
    [InlineData(0, 1, GamepadButton.UpArrow)]
    [InlineData(0, -1, GamepadButton.DownArrow)]
    [InlineData(-1, 0, GamepadButton.LeftArrow)]
    [InlineData(1, 0, GamepadButton.RightArrow)]
    public void WhenTheDirectionalPadIsPressed_ThenItsArrowIsRead(
        float x,
        float y,
        GamepadButton arrow)
    {
        SetPosition(GamepadSelectors.DirectionalPad, x, y);

        AppleGamepads.ReadController(_controller, out var reading);

        Assert.Equal([arrow], GetHeld(reading));
    }

    [Fact]
    public void WhenTheSticksAndTriggersMove_ThenEachIsRead()
    {
        SetPosition(GamepadSelectors.LeftThumbstick, 0.5f, -0.25f);
        SetPosition(GamepadSelectors.RightThumbstick, -1, 0.75f);
        SetFloat(ObjectiveC.Send(_gamepad, GamepadSelectors.LeftTrigger), ObjectiveC.Selector("setValue:"u8), 0.25f);
        SetFloat(ObjectiveC.Send(_gamepad, GamepadSelectors.RightTrigger), ObjectiveC.Selector("setValue:"u8), 0.5f);

        AppleGamepads.ReadController(_controller, out var reading);

        var expected = new GamepadReading
        {
            LeftStick = new Vector2(0.5f, -0.25f),
            RightStick = new Vector2(-1, 0.75f),
            LeftTrigger = 0.25f,
            RightTrigger = 0.5f
        };
        Assert.Equal(expected, reading);
    }

    private static byte[] Encode(string name)
    {
        return System.Text.Encoding.UTF8.GetBytes(name + '\0');
    }

    private static GamepadButton[] GetHeld(in GamepadReading reading)
    {
        var buttons = reading.Buttons;
        return [.. Enum.GetValues<GamepadButton>().Where(button => buttons.IsHeld((int)button))];
    }

    private void SetPosition(
        nint selector,
        float x,
        float y)
    {
        SetFloats(ObjectiveC.Send(_gamepad, selector), ObjectiveC.Selector("setValueForXAxis:yAxis:"u8), x, y);
    }

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    private static partial void SetFloat(
        nint receiver,
        nint selector,
        float argument0);

    [LibraryImport(NativeLibraries.ObjectiveC, EntryPoint = "objc_msgSend")]
    private static partial void SetFloats(
        nint receiver,
        nint selector,
        float argument0,
        float argument1);
}
