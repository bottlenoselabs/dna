// Copyright (c) Bottlenose Labs Inc. (https://github.com/bottlenoselabs). All rights reserved.
// Licensed under the MIT license. See LICENSE file in the Git repository root directory for full license information.

using System.Text;

namespace bottlenoselabs.Dna.Framework.Tests;

public sealed class InputControlNamesTests
{
    [Theory]
    [InlineData(Key.W, "W")]
    [InlineData(Key.Digit1, "1")]
    [InlineData(Key.Space, "Space")]
    [InlineData(Key.Escape, "Esc")]
    [InlineData(Key.RightShift, "Right Shift")]
    [InlineData(Key.CapsLock, "Caps Lock")]
    [InlineData(Key.LeftShift, "Left Shift")]
    [InlineData(Key.LeftArrow, "Left arrow")]
    [InlineData(Key.RightArrow, "Right arrow")]
    [InlineData(Key.UpArrow, "Up arrow")]
    [InlineData(Key.DownArrow, "Down arrow")]
    public void WhenAKeyIsNamed_ThenItIsWhatAPlayerReads(Key key, string name)
    {
        Assert.Equal(name, GetName(new InputControl(key)));
    }

    [Theory]
    [InlineData(Key.LeftAlt, "Left Option", "Left Alt")]
    [InlineData(Key.RightControl, "Right Control", "Right Ctrl")]
    [InlineData(Key.LeftSuper, "Command", "The Windows key")]
    [InlineData(Key.Backspace, "Delete", "Backspace")]
    [InlineData(Key.Delete, "Forward delete", "Delete")]
    [InlineData(Key.Enter, "Return", "Enter")]
    [InlineData(Key.NumLock, "Clear", "Num Lock")]
    public void WhenAKeyIsNamed_ThenItsNameIsTheKeyboards(
        Key key,
        string macName,
        string windowsName)
    {
        var expected = TargetPlatform.IsMacOS ? macName : windowsName;

        Assert.Equal(expected, GetName(new InputControl(key)));
    }

    [Theory]
    [InlineData(MouseButton.Left, "Left mouse button")]
    [InlineData(MouseButton.Right, "Right mouse button")]
    public void WhenAMouseButtonIsNamed_ThenItIsWhatAPlayerReads(MouseButton button, string name)
    {
        Assert.Equal(name, GetName(new InputControl(button)));
    }

    [Theory]
    [InlineData(GamepadButton.West, "X")]
    [InlineData(GamepadButton.RightTrigger, "Right trigger")]
    [InlineData(GamepadButton.LeftShoulder, "Left bumper")]
    [InlineData(GamepadButton.UpArrow, "D-pad up")]
    [InlineData(GamepadButton.DownArrow, "D-pad down")]
    [InlineData(GamepadButton.LeftArrow, "D-pad left")]
    [InlineData(GamepadButton.RightArrow, "D-pad right")]
    [InlineData(GamepadButton.South, "A")]
    [InlineData(GamepadButton.East, "B")]
    [InlineData(GamepadButton.North, "Y")]
    [InlineData(GamepadButton.LeftTrigger, "Left trigger")]
    [InlineData(GamepadButton.RightShoulder, "Right bumper")]
    [InlineData(GamepadButton.LeftStick, "Left stick press")]
    [InlineData(GamepadButton.RightStick, "Right stick press")]
    public void WhenAGamepadButtonIsNamed_ThenItIsWhatAPlayerReads(GamepadButton button, string name)
    {
        Assert.Equal(name, GetName(new InputControl(button)));
    }

    [Fact]
    public void WhenEachKeyAndMouseButtonIsNamed_ThenNoneIsEmptyAndNoneIsTheSame()
    {
        var names = new List<string>();
        foreach (var key in Enum.GetValues<Key>())
        {
            AddName(names, new InputControl(key));
        }

        foreach (var button in Enum.GetValues<MouseButton>())
        {
            AddName(names, new InputControl(button));
        }
    }

    [Fact]
    public void WhenEachGamepadButtonIsNamed_ThenNoneIsEmptyAndNoneIsTheSame()
    {
        var names = new List<string>();
        foreach (var button in Enum.GetValues<GamepadButton>())
        {
            AddName(names, new InputControl(button));
        }
    }

    private static void AddName(List<string> names, InputControl control)
    {
        if (!control.IsNone && control.Key != Key.RightSuper)
        {
            var name = GetName(control);
            Assert.NotEqual(string.Empty, name);
            Assert.DoesNotContain(name, names);
            names.Add(name);
        }
    }

    private static string GetName(InputControl control)
    {
        return Encoding.UTF8.GetString(InputControlNames.Get(control).AsUtf8());
    }
}
